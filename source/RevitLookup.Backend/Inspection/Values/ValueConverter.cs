// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using System.Collections;
using System.Globalization;
using System.Reflection;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Inspection.Previews;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using EngineState = LookupEngine.Abstractions.Enums.MemberState;

namespace RevitLookup.Backend.Inspection.Values;

/// <summary>
///     Converts the values of members to the values of the contract.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="paths">The paths of the objects.</param>
/// <param name="values">The reader of the values of the Revit types.</param>
/// <param name="revitUnits">The units of Revit.</param>
/// <param name="previews">The drawings of the objects.</param>
/// <param name="composer">The reader of the objects.</param>
/// <param name="transactions">The transactions of the documents.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
public sealed class ValueConverter<TDocument>(ObjectPaths<TDocument> paths, IRevitValues values, IRevitUnits<TDocument> revitUnits, IRevitPreviews<TDocument> previews, ObjectComposer<TDocument> composer, IRevitTransactions<TDocument> transactions) where TDocument : class
{
    /// <summary>
    ///     The number of the first items that a description of a collection contains.
    /// </summary>
    /// <remarks>The window requests the same number of items for a member with a collection.</remarks>
    private const int DescribedItemCount = 3;

    private const string VoidText = "No return value";

    /// <summary>
    ///     Converts a member and its value.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="declaration">The member without its value.</param>
    /// <param name="step">The step of the path from <paramref name="owner" /> to the value.</param>
    /// <param name="owner">The object that returned the value.</param>
    /// <param name="format">The limits and the units of the value.</param>
    /// <param name="batch">The batch that opens an object.</param>
    /// <returns>The declaration with the state, and with the value or the exception if the member was evaluated.</returns>
    public InspectedMember ConvertMember(DecomposedMember member, InspectedMember declaration, string step, InspectedSource<TDocument> owner, ValueFormat format, ObjectBatch<TDocument> batch)
    {
        if (member is { State: EngineState.Failed or EngineState.Disabled, Value.RawValue: Exception exception })
        {
            return transactions.IsTransactionRequired(exception)
                ? declaration with { State = MemberState.Deferred }
                : declaration with { State = MemberState.Failed, Exception = exception.ToMemberExceptionInfo() };
        }

        if (member.Value.RawValue is IEnumerable<IVariant> variants && variants.Any(variant => variant.Exception is { } variantException && transactions.IsTransactionRequired(variantException)))
        {
            return declaration with { State = MemberState.Deferred };
        }

        if (member.State is not EngineState.Evaluated)
        {
            return declaration with { State = MemberCatalog.GetDeclaredState(member) };
        }

        var isCalled = declaration.Kind is not MemberKind.Event;

        try
        {
            return declaration with
            {
                State = MemberState.Evaluated,
                Value = Convert(member.Value, member.MemberInfo, step, owner, format, batch),
                ComputationMilliseconds = isCalled ? member.ComputationTime : null,
                AllocatedBytes = isCalled ? member.AllocatedBytes : null
            };
        }
        catch (Exception conversionException)
        {
            // Revit calculates the items of some collections during their enumeration
            return declaration with { State = MemberState.Failed, Exception = conversionException.ToMemberExceptionInfo() };
        }
    }

    /// <summary>
    ///     Converts the value of a member.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <param name="member">The member, or <see langword="null" /> for an extension and an item of a collection.</param>
    /// <param name="step">The step of the path from <paramref name="owner" /> to the value.</param>
    /// <param name="owner">The object that returned the value.</param>
    /// <param name="format">The limits and the units of the value.</param>
    /// <param name="batch">The batch that opens an object.</param>
    /// <returns>The converted value.</returns>
    /// <remarks>A collection with a quantity, for example a curve loop with its length, has the value of another object.</remarks>
    public InspectedValue Convert(DecomposedValue value, MemberInfo? member, string step, InspectedSource<TDocument> owner, ValueFormat format, ObjectBatch<TDocument> batch)
    {
        if (value.RawValue is not { } rawValue)
        {
            return ConvertNull(member);
        }

        if (rawValue is double number && values.FindSpecification(owner.Value, member) is { } specification && CreateQuantityConverter(owner.Document, format.Units).Convert(number, specification) is { } quantity)
        {
            return quantity;
        }

        if (ConvertPlainValue(rawValue, owner.Document, format) is { } plainValue)
        {
            return plainValue;
        }

        var source = new InspectedSource<TDocument>(rawValue, owner.Document, $"{owner.Path}{step}")
        {
            DeclaredType = member?.GetValueType(),
            Description = value.Description
        };

        var objectQuantity = ReadQuantity(value.Descriptor, owner.Document, format.Units);

        return objectQuantity is null && value.Descriptor is IDescriptorEnumerator enumerator
            ? ConvertCollection(enumerator, source, format, batch.Add)
            : ConvertObject(value, source, objectQuantity, format, batch.Add);
    }

    /// <summary>
    ///     Converts an open object to the value of a member that returns it.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="value">The value of <paramref name="source" />.</param>
    /// <param name="source">The object, or the value for a key if the object is an item of a dictionary.</param>
    /// <param name="units">The units of the quantities.</param>
    /// <returns>The converted value, which contains <paramref name="objectId" /> if it opens.</returns>
    /// <remarks>
    ///     A collection with a quantity, for example a curve loop with its length, has the value of another object.
    ///     A collection whose enumeration fails has this value too, because the request of its items returns the exception.
    /// </remarks>
    public InspectedValue Convert(string objectId, DecomposedValue value, InspectedSource<TDocument> source, QuantityUnitSystem units)
    {
        var format = new ValueFormat(DescribedItemCount, int.MaxValue, units);

        if (ConvertPlainValue(source.Value, source.Document, format) is { } plainValue)
        {
            return plainValue;
        }

        var quantity = ReadQuantity(value.Descriptor, source.Document, units);

        if (quantity is not null || value.Descriptor is not IDescriptorEnumerator enumerator)
        {
            return ConvertObject(value, source, quantity, format, _ => objectId);
        }

        try
        {
            return ConvertCollection(enumerator, source, format, _ => objectId);
        }
        catch (Exception)
        {
            return ConvertObject(value, source, quantity: null, format, _ => objectId);
        }
    }

    /// <summary>
    ///     Reads the quantity that describes an object.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <param name="document">The document of the object, or <see langword="null" /> if the object has none.</param>
    /// <param name="units">The units of the quantity.</param>
    /// <returns>The quantity, or <see langword="null" /> if the descriptor defines none.</returns>
    public QuantityValue? ReadQuantity(Descriptor? descriptor, TDocument? document, QuantityUnitSystem units)
    {
        return values.GetQuantity(descriptor) is var (value, specification) ? CreateQuantityConverter(document, units).Convert(value, specification) : null;
    }

    /// <summary>
    ///     Converts a number without a specification to the quantities that it can mean.
    /// </summary>
    /// <param name="value">The finite number in an internal unit.</param>
    /// <param name="document">The document of the object that returned the number, or <see langword="null" /> if the object has none.</param>
    /// <param name="units">The units of the quantities.</param>
    /// <returns>The number as a length, an area, a volume, and an angle.</returns>
    public ConvertNumberResult ConvertNumber(double value, TDocument? document, QuantityUnitSystem units)
    {
        var converter = CreateQuantityConverter(document, units);

        return new ConvertNumberResult
        {
            Length = converter.Convert(value, QuantityKind.Length),
            Area = converter.Convert(value, QuantityKind.Area),
            Volume = converter.Convert(value, QuantityKind.Volume),
            Angle = converter.Convert(value, QuantityKind.Angle)
        };
    }

    /// <summary>
    ///     Returns the text of a key.
    /// </summary>
    /// <param name="key">The key of an item of a dictionary.</param>
    /// <param name="document">The document that the descriptors receive.</param>
    /// <param name="units">The units of the quantities.</param>
    /// <returns>A text in quotation marks, another value without them, or the name of an object.</returns>
    public string FormatKey(object? key, TDocument? document, QuantityUnitSystem units)
    {
        return key is string text ? InspectionPath.FormatKey(text)[1..^1] : ReadItem(key, document, new ValueFormat(DescribedItemCount, int.MaxValue, units)).Text;
    }

    /// <summary>
    ///     Returns the text of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <param name="type">The type of the object.</param>
    /// <param name="maxLength">The maximum number of characters.</param>
    /// <returns>The text of a value that isn't an object, or the name of the object.</returns>
    public string GetText(DecomposedObject value, ObjectType type, int maxLength)
    {
        return ConvertPlainValue(value.RawValue!, maxLength)?.Text ?? ValueText.Limit(type.GetObjectName(value.Name, value.TypeName), maxLength);
    }

    /// <summary>
    ///     Reads the items of a collection.
    /// </summary>
    /// <param name="source">The collection.</param>
    /// <returns>The items in the order of the collection, or no items if the object isn't a collection.</returns>
    public IEnumerable<object?> GetItems(InspectedSource<TDocument> source)
    {
        return source.Items ?? GetItems(composer.ReadObject(source.Value, source.Document).Descriptor);
    }

    /// <summary>
    ///     Stores the items of a collection that calculates them during each enumeration.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <returns>The object with its items, or the same object if it isn't such a collection or its enumeration fails.</returns>
    /// <remarks>The request of the items returns the exception of the enumeration.</remarks>
    public InspectedSource<TDocument> StoreItems(InspectedSource<TDocument> source)
    {
        try
        {
            return composer.ReadObject(source.Value, source.Document).Descriptor is IDescriptorEnumerator enumerator ? StoreItems(source, enumerator) : source;
        }
        catch (Exception)
        {
            return source;
        }
    }

    /// <summary>
    ///     Reads the items of a collection.
    /// </summary>
    /// <param name="descriptor">The descriptor of the collection, or <see langword="null" /> if the object has none.</param>
    /// <returns>The items in the order of the collection, or no items if the object isn't a collection.</returns>
    public static IEnumerable<object?> GetItems(Descriptor? descriptor)
    {
        return descriptor is IDescriptorEnumerator enumerator ? EnumerateItems(enumerator) : [];
    }

    private QuantityConverter<TDocument> CreateQuantityConverter(TDocument? document, QuantityUnitSystem units)
    {
        return new QuantityConverter<TDocument>(revitUnits, document, units);
    }

    private InspectedValue? ConvertPlainValue(object value, TDocument? document, ValueFormat format)
    {
        var plainValue = ConvertPlainValue(value, format.MaxTextLength);

        return plainValue is VectorValue vector && values.GetCoordinates(value) is { IsDirection: false }
            ? vector with { Quantities = CreateQuantityConverter(document, format.Units).ConvertCoordinates(vector.X, vector.Y, vector.Z) }
            : plainValue;
    }

    private InspectedValue? ConvertPlainValue(object value, int maxTextLength)
    {
        return value switch
        {
            bool boolean => new BooleanValue { Value = boolean, Text = ValueText.Format(boolean) },
            string text when IsAbsolutePath(text) => new FileValue { Path = text, Text = ValueText.Limit(text, maxTextLength) },
            string text => ConvertText(text, maxTextLength),
            Enum enumeration => new EnumValue { Name = enumeration.ToString(), Text = enumeration.ToString() },
            sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal => new NumberValue
            {
                Value = ((IConvertible)value).ToDouble(CultureInfo.InvariantCulture),
                Text = ValueText.Format(value)
            },
            char or Guid or DateTime or DateTimeOffset or TimeSpan or Version or Uri => ConvertText(ValueText.Format(value), maxTextLength),
            FileSystemInfo file => new FileValue { Path = file.FullName, Text = ValueText.Limit(file.FullName, maxTextLength) },
            _ when values.GetCoordinates(value) is var (x, y, z, _) => new VectorValue
            {
                X = x,
                Y = y,
                Z = z,
                Text = $"{ValueText.FormatNumber(x)}, {ValueText.FormatNumber(y)}, {ValueText.FormatNumber(z)}"
            },
            _ => values.ConvertValue(value)
        };
    }

    private InspectedValue ConvertObject(DecomposedValue value, InspectedSource<TDocument> source, QuantityValue? quantity, ValueFormat format, Func<InspectedSource<TDocument>, string> open)
    {
        if (previews.GetImageSize(source.Value) is { } size)
        {
            return new ImageValue
            {
                ObjectId = open.Invoke(source),
                WidthPixels = size.Width,
                HeightPixels = size.Height,
                Text = $"{ValueText.Format(size.Width)} × {ValueText.Format(size.Height)} pixels"
            };
        }

        return new ObjectValue
        {
            ObjectId = open.Invoke(source),
            Text = ValueText.Join(ValueText.Limit(source.Type.GetObjectName(value.Name, value.TypeName), format.MaxTextLength), quantity?.Text),
            Identity = paths.GetIdentity(source.Value, source.Document),
            Quantity = quantity
        };
    }

    private CollectionValue ConvertCollection(IDescriptorEnumerator enumerator, InspectedSource<TDocument> source, ValueFormat format, Func<InspectedSource<TDocument>, string> open)
    {
        var firstItems = new List<string>();
        var firstQuantities = new List<QuantityValue?>();
        source = StoreItems(source, enumerator);
        var itemCount = source.Items?.Count ?? ((ICollection)source.Value).Count;

        // The name of an item can change the collection during its enumeration
        foreach (var item in (source.Items ?? EnumerateItems(enumerator)).Take(format.MaxItemCount).ToList())
        {
            var (text, quantity) = ReadItem(item, source.Document, format);
            firstItems.Add(text);
            firstQuantities.Add(quantity);
        }

        var noun = source.Value is IVariant ? "variant" : "item";

        return new CollectionValue
        {
            ObjectId = open.Invoke(source),
            ItemCount = itemCount,
            FirstItems = firstItems,
            FirstQuantities = firstQuantities.Exists(static quantity => quantity is not null) ? firstQuantities : null,
            Text = itemCount == 1 ? $"1 {noun}" : $"{itemCount.ToString("N0", CultureInfo.InvariantCulture)} {noun}s"
        };
    }

    private static InspectedSource<TDocument> StoreItems(InspectedSource<TDocument> source, IDescriptorEnumerator enumerator)
    {
        return source.Items is not null || source.Value is ICollection ? source : source with { Items = EnumerateItems(enumerator).ToList() };
    }

    private (string Text, QuantityValue? Quantity) ReadItem(object? item, TDocument? document, ValueFormat format)
    {
        if (item is IVariant { Description: { } description } namedVariant)
        {
            var text = namedVariant switch
            {
                { Exception: { } exception } => $"{description}: {TypeName.Shorten(exception.GetType().ToString())}",
                { Value: { } result } when ConvertPlainValue(result, format.MaxTextLength) is { } plainResult => $"{description}: {plainResult.Text}",
                _ => description
            };

            return (ValueText.Limit(text, format.MaxTextLength), null);
        }

        var value = item is IVariant variant ? variant.Value : item;
        if (value is null)
        {
            return (ValueText.Null, null);
        }

        if (ConvertPlainValue(value, format.MaxTextLength) is { } plainValue)
        {
            return (plainValue.Text, null);
        }

        var itemObject = composer.ReadObject(item!, document);
        var quantity = ReadQuantity(itemObject.Descriptor, document, format.Units);

        return (ValueText.Join(ValueText.Limit(ObjectType.FromValue(value).GetObjectName(itemObject.Name, itemObject.TypeName), format.MaxTextLength), quantity?.Text), quantity);
    }

    private InspectedValue ConvertNull(MemberInfo? member)
    {
        var type = member?.GetValueType();

        if (type == typeof(void))
        {
            return new VoidValue { Text = VoidText };
        }

        var shape = type switch
        {
            null => NullShape.Object,
            _ when type == typeof(string) => NullShape.Text,
            _ when values.IsColor(type) => NullShape.Color,
            _ => NullShape.Object
        };

        return new NullValue { Shape = shape, Text = ValueText.Null };
    }

    private static IEnumerable<object?> EnumerateItems(IDescriptorEnumerator descriptor)
    {
        var enumerator = descriptor.Enumerator;

        try
        {
            while (enumerator.MoveNext())
            {
                yield return enumerator.Current;
            }
        }
        finally
        {
            (enumerator as IDisposable)?.Dispose();
        }
    }

    private static bool IsAbsolutePath(string text)
    {
        var isLocalPath = text.Length > 2 && char.IsLetter(text[0]) && text[1] == ':' && text[2] is '\\' or '/';
        var isNetworkPath = text.StartsWith(@"\\", StringComparison.Ordinal);

        return (isLocalPath || isNetworkPath) && text.IndexOfAny(['"', '<', '>', '|', '*', '?', '\r', '\n']) < 0;
    }

    private static TextValue ConvertText(string text, int maxLength)
    {
        var limitedText = ValueText.Limit(text, maxLength);

        return new TextValue
        {
            Text = limitedText,
            Length = limitedText.Length == text.Length ? null : text.Length
        };
    }
}

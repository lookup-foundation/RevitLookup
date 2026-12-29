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
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Backend.Inspection.Values;

/// <summary>
///     Converts the values of members to the values of the contract.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="model">The model that converts the values of the Revit types.</param>
/// <param name="composer">The reader of the objects.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class ValueConverter<TDocument>(IRevitModel<TDocument> model, ObjectComposer<TDocument> composer) where TDocument : class
{
    private const string VoidText = "No return value";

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
    public InspectedValue Convert(DecomposedValue value, MemberInfo? member, string step, InspectedSource<TDocument> owner, ValueFormat format, ObjectBatch<TDocument> batch)
    {
        if (value.RawValue is not { } rawValue)
        {
            return ConvertNull(member);
        }

        if (rawValue is double number && model.ConvertQuantity(number, owner.Value, member, owner.Document, format.Units) is { } quantity)
        {
            return quantity;
        }

        if (ConvertPlainValue(rawValue, format.MaxTextLength) is { } plainValue)
        {
            return plainValue is VectorValue vector ? vector with { Quantities = model.ConvertCoordinates(rawValue, owner.Document, format.Units) } : plainValue;
        }

        var source = new InspectedSource<TDocument>(rawValue, owner.Document, $"{owner.Path}{step}")
        {
            DeclaredType = member?.GetValueType(),
            Description = value.Description
        };

        if (value.Descriptor is IDescriptorEnumerator enumerator)
        {
            return ConvertCollection(enumerator, source, format, batch);
        }

        if (model.GetImageSize(rawValue) is { } size)
        {
            return new ImageValue
            {
                ObjectId = batch.Add(source),
                WidthPixels = size.Width,
                HeightPixels = size.Height,
                Text = $"{ValueText.Format(size.Width)} × {ValueText.Format(size.Height)} pixels"
            };
        }

        var objectQuantity = model.ConvertQuantity(value.Descriptor, owner.Document, format.Units);

        return new ObjectValue
        {
            ObjectId = batch.Add(source),
            Text = ValueText.Join(ValueText.Limit(source.Type.GetObjectName(value.Name, value.TypeName), format.MaxTextLength), objectQuantity?.Text),
            Identity = model.GetIdentity(rawValue, owner.Document),
            Quantity = objectQuantity
        };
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
                Value = ((IConvertible)value).ToDouble(provider: null),
                Text = ValueText.Format(value)
            },
            char or Guid or DateTime or DateTimeOffset or TimeSpan or Version or Uri => ConvertText(ValueText.Format(value), maxTextLength),
            FileSystemInfo file => new FileValue { Path = file.FullName, Text = ValueText.Limit(file.FullName, maxTextLength) },
            _ => model.ConvertValue(value)
        };
    }

    private CollectionValue ConvertCollection(IDescriptorEnumerator enumerator, InspectedSource<TDocument> source, ValueFormat format, ObjectBatch<TDocument> batch)
    {
        var firstItems = new List<string>();
        var firstQuantities = new List<QuantityValue?>();
        source = StoreItems(source, enumerator);
        var itemCount = source.Items?.Count ?? ((ICollection)source.Value).Count;

        // The name of an item can change the collection, so its enumeration ends before them
        foreach (var item in (source.Items ?? EnumerateItems(enumerator)).Take(format.MaxItemCount).ToList())
        {
            var (text, quantity) = ReadItem(item, source.Document, format);
            firstItems.Add(text);
            firstQuantities.Add(quantity);
        }

        var noun = source.Value is IVariant ? "variant" : "item";

        return new CollectionValue
        {
            ObjectId = batch.Add(source),
            ItemCount = itemCount,
            FirstItems = firstItems,
            FirstQuantities = firstQuantities.Exists(static quantity => quantity is not null) ? firstQuantities : null,
            Text = itemCount == 1 ? $"1 {noun}" : $"{itemCount.ToString("N0", CultureInfo.InvariantCulture)} {noun}s"
        };
    }

    private static InspectedSource<TDocument> StoreItems(InspectedSource<TDocument> source, IDescriptorEnumerator enumerator)
    {
        return source.Value is ICollection ? source : source with { Items = EnumerateItems(enumerator).ToList() };
    }

    private (string Text, QuantityValue? Quantity) ReadItem(object? item, TDocument? document, ValueFormat format)
    {
        if (item is IVariant { Description: { } description })
        {
            return (ValueText.Limit(description, format.MaxTextLength), null);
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
        var quantity = model.ConvertQuantity(itemObject.Descriptor, document, format.Units);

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
            _ when model.IsColor(type) => NullShape.Color,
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

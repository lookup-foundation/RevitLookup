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

using System.Globalization;
using System.Reflection;
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Converts the texts of arguments to the values of parameters.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="documents">The documents of Revit.</param>
/// <param name="arguments">The converter to the values of the Revit types.</param>
internal sealed class ArgumentParser<TDocument>(IRevitDocuments<TDocument> documents, IRevitArguments<TDocument> arguments) where TDocument : class
{
    /// <summary>
    ///     Returns the kind of the text that describes a value of a type.
    /// </summary>
    /// <param name="type">The type of the parameter.</param>
    /// <returns>The kind of the value or of one item of a collection, or <see cref="ArgumentKind.Unsupported" /> if the parser converts no text to a value of the type.</returns>
    public ArgumentKind GetKind(Type type)
    {
        var valueType = Nullable.GetUnderlyingType(type) ?? type;

        return valueType == typeof(TDocument) ? ArgumentKind.Document : GetItemKind(ArgumentCollection.FindItemType(valueType) ?? valueType);
    }

    /// <summary>
    ///     Converts the text of an argument.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="parameter">The parameter of the method.</param>
    /// <param name="document">The document of the object.</param>
    /// <param name="argument">When this method returns, contains the value of the argument if the text describes it.</param>
    /// <returns><see langword="true" /> if the text describes a value of the parameter; otherwise, <see langword="false" />.</returns>
    /// <remarks>The text of the default value selects this value, for example <c>null</c> for an optional <see cref="string" />.</remarks>
    public bool TryParse(string text, ParameterInfo parameter, TDocument? document, out object? argument)
    {
        if (parameter.HasDefaultValue && text == ValueText.Format(parameter.DefaultValue))
        {
            argument = parameter.DefaultValue;

            return true;
        }

        return TryParse(text, parameter.ParameterType, document, out argument);
    }

    /// <summary>
    ///     Converts the text of a value.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="type">The type of the value.</param>
    /// <param name="document">The document of the object.</param>
    /// <param name="value">When this method returns, contains the value if the text describes it.</param>
    /// <returns><see langword="true" /> if the text describes a value of the type; otherwise, <see langword="false" />.</returns>
    /// <remarks>
    ///     An empty text selects the document of the object for the type <typeparamref name="TDocument" />.
    ///     The text <c>null</c> selects <see langword="null" /> for each nullable type other than <see cref="string" />.
    ///     A comma separates the items of a collection, for example <c>1001, 1002</c>. An item with commas has parentheses, for example <c>(0, 0, 1), (1, 0, 0)</c>.
    /// </remarks>
    public bool TryParse(string text, Type type, TDocument? document, out object? value)
    {
        var valueType = Nullable.GetUnderlyingType(type) ?? type;

        if (text == ValueText.Null && type != typeof(string) && (valueType != type || !type.IsValueType))
        {
            value = null;

            return true;
        }

        value = valueType switch
        {
            _ when valueType == typeof(TDocument) => FindDocument(text, document),
            _ when ArgumentCollection.FindItemType(valueType) is { } itemType => ParseCollection(text, valueType, itemType, document),
            _ => ParseItem(text, valueType, document)
        };

        return value is not null;
    }

    /// <summary>
    ///     Describes the correct text of an argument.
    /// </summary>
    /// <param name="text">The text for which <see cref="TryParse(string, Type, TDocument, out object)" /> returned <see langword="false" />.</param>
    /// <param name="type">The type of the parameter.</param>
    /// <param name="document">The document of the object.</param>
    /// <returns>The message. The message about a collection describes its first wrong item.</returns>
    public string DescribeError(string text, Type type, TDocument? document)
    {
        var valueType = Nullable.GetUnderlyingType(type) ?? type;

        if (valueType == typeof(TDocument))
        {
            return text.Length == 0 ? "Select one of the open documents." : "Revit closed the document. Select another one.";
        }

        return ArgumentCollection.FindItemType(valueType) is { } itemType
            ? DescribeError(ArgumentCollection.Split(text).First(item => ParseItem(item, itemType, document) is null), itemType, isItem: true)
            : DescribeError(text, valueType, isItem: false);
    }

    private string DescribeError(string text, Type type, bool isItem)
    {
        var typeName = TypeName.Shorten(type.ToString());

        return GetItemKind(type) switch
        {
            ArgumentKind.Text => "Enter one character.",
            ArgumentKind.Boolean => "Enter true or false.",
            ArgumentKind.Number when type == typeof(double) || type == typeof(float) || type == typeof(decimal) => "Enter a number, for example 3.28.",
            ArgumentKind.Number => FormattableString.Invariant($"Enter a whole number from {type.GetField(nameof(int.MinValue))!.GetValue(null)} to {type.GetField(nameof(int.MaxValue))!.GetValue(null)}."),
            ArgumentKind.Date => "Enter a date, for example 2027-01-31.",
            ArgumentKind.Guid => "Enter a GUID.",
            ArgumentKind.Enum when isItem => $"Enter the names of the values of {typeName} with commas between them.",
            ArgumentKind.Enum => $"Enter the name of a value of {typeName}.",
            ArgumentKind.Vector => "Enter three numbers with commas between them, for example 0, 0, 1.",
            ArgumentKind.Uv => "Enter two numbers with a comma between them, for example 0.5, 0.5.",
            ArgumentKind.ElementId or ArgumentKind.CategoryId when text.Length > 0 && arguments.IsDocumentObject(type) => $"The document doesn't contain an object of the class {typeName} with the ID {text}.",
            ArgumentKind.ElementId => "Enter the ID of an element.",
            ArgumentKind.CategoryId => "Enter the ID of a category.",
            _ => $"Only a C# script can pass an argument of the type {typeName}."
        };
    }

    private object? ParseCollection(string text, Type type, Type itemType, TDocument? document)
    {
        var texts = ArgumentCollection.Split(text);
        var items = Array.CreateInstance(itemType, texts.Count);

        for (var i = 0; i < texts.Count; i++)
        {
            if (ParseItem(texts[i], itemType, document) is not { } item)
            {
                return null;
            }

            items.SetValue(item, i);
        }

        return ArgumentCollection.Create(type, items);
    }

    private object? ParseItem(string text, Type type, TDocument? document)
    {
        try
        {
            if (Parse(text, type) is { } value)
            {
                return value;
            }
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException)
        {
            return null;
        }

        return arguments.ParseArgument(text, type, document);
    }

    private TDocument? FindDocument(string text, TDocument? document)
    {
        return text.Length == 0 ? document : documents.FindDocument(text);
    }

    private object? Parse(string text, Type type)
    {
        return GetItemKind(type) switch
        {
            ArgumentKind.Text or ArgumentKind.Boolean => Convert.ChangeType(text, type, CultureInfo.InvariantCulture),
            ArgumentKind.Number => ParseNumber(text, type),
            ArgumentKind.Date => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
            ArgumentKind.Guid => Guid.Parse(text),
            ArgumentKind.Enum => Enum.Parse(type, text),
            _ => null
        };
    }

    private static object ParseNumber(string text, Type type)
    {
        return Type.GetTypeCode(type) switch
        {
            // Convert.ChangeType ignores each comma, and "3,28" becomes 328
            TypeCode.Double => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
            TypeCode.Single => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
            TypeCode.Decimal => decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
            _ => Convert.ChangeType(text, type, CultureInfo.InvariantCulture)
        };
    }

    private ArgumentKind GetItemKind(Type type)
    {
        return Type.GetTypeCode(type) switch
        {
            _ when type.IsEnum => ArgumentKind.Enum,
            _ when type == typeof(Guid) => ArgumentKind.Guid,
            TypeCode.String or TypeCode.Char => ArgumentKind.Text,
            TypeCode.Boolean => ArgumentKind.Boolean,
            TypeCode.DateTime => ArgumentKind.Date,
            TypeCode.Object or TypeCode.DBNull => arguments.GetArgumentKind(type),
            _ => ArgumentKind.Number
        };
    }
}

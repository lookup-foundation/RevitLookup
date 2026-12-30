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
using RevitLookup.Backend.Inspection.Values;

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Converts the texts of arguments to the values of parameters.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="model">The model that converts the values of the Revit types.</param>
internal sealed class ArgumentParser<TDocument>(IRevitModel<TDocument> model) where TDocument : class
{
    /// <summary>
    ///     Checks whether a text describes a value of a type.
    /// </summary>
    /// <param name="type">The type of the parameter.</param>
    /// <returns><see langword="true" /> if a method converts a text to a value of the type; otherwise, <see langword="false" />.</returns>
    public bool CanParse(Type type)
    {
        var valueType = Nullable.GetUnderlyingType(type) ?? type;
        var itemType = ArgumentCollection.FindItemType(valueType) ?? valueType;

        return valueType == typeof(TDocument) || itemType == typeof(Guid) || Type.GetTypeCode(itemType) is not (TypeCode.Object or TypeCode.DBNull) || model.CanParseArgument(itemType);
    }

    /// <summary>
    ///     Checks whether the text of an argument identifies a document or an object of a document.
    /// </summary>
    /// <param name="type">The type of the parameter.</param>
    /// <returns><see langword="true" /> if the conversion of a text fails because Revit has no such object; otherwise, <see langword="false" />.</returns>
    public bool IsReference(Type type)
    {
        return type == typeof(TDocument) || model.IsDocumentObject(ArgumentCollection.FindItemType(type) ?? type);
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
        return Parse(text, type) ?? model.ParseArgument(text, type, document);
    }

    private TDocument? FindDocument(string text, TDocument? document)
    {
        return text.Length == 0 ? document : model.FindDocument(text);
    }

    private static object? Parse(string text, Type type)
    {
        try
        {
            return type switch
            {
                { IsEnum: true } => Enum.Parse(type, text),
                _ when type == typeof(Guid) => Guid.Parse(text),
                _ when type == typeof(DateTime) => DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                // Convert.ChangeType ignores each comma, and "3,28" becomes 328
                _ when type == typeof(double) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
                _ when type == typeof(float) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
                _ when type == typeof(decimal) => decimal.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture),
                _ when typeof(IConvertible).IsAssignableFrom(type) => Convert.ChangeType(text, type, CultureInfo.InvariantCulture),
                _ => null
            };
        }
        catch (Exception exception) when (exception is FormatException or OverflowException or ArgumentException)
        {
            return null;
        }
    }
}

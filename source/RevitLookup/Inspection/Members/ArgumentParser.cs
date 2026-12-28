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
using RevitLookup.Inspection.Values;

namespace RevitLookup.Inspection.Members;

/// <summary>
///     Converts the texts of arguments to the values of parameters.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="model">The model that converts the values of the Revit types.</param>
internal sealed class ArgumentParser<TDocument>(IRevitModel<TDocument> model) where TDocument : class
{
    /// <summary>
    ///     Converts the text of an argument.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="type">The type of the parameter.</param>
    /// <param name="document">The document of the object.</param>
    /// <param name="argument">When this method returns, contains the value of the argument if the text describes it.</param>
    /// <returns><see langword="true" /> if the text describes a value of the type; otherwise, <see langword="false" />.</returns>
    /// <remarks>
    ///     An empty text selects the document of the object for a parameter of the type <typeparamref name="TDocument" />.
    ///     The text <c>null</c> selects <see langword="null" /> for a class other than <see cref="string" />.
    /// </remarks>
    public bool TryParse(string text, Type type, TDocument? document, out object? argument)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        if (text == ValueText.Null && !type.IsValueType && type != typeof(string))
        {
            argument = null;

            return true;
        }

        argument = type == typeof(TDocument) ? FindDocument(text, document) : Parse(text, type) ?? model.ParseArgument(text, type, document);

        return argument is not null;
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

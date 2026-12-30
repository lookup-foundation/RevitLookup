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
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Inspection.Objects;

namespace RevitLookup.Inspection.Members;

/// <summary>
///     Converts the texts of arguments to the values of the Revit API.
/// </summary>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal static class RevitArguments
{
    /// <summary>
    ///     Returns the kind of the text that describes a value of a type.
    /// </summary>
    /// <param name="type">The type of the parameter.</param>
    /// <returns>The kind of the text that <see cref="Parse" /> converts, or <see cref="ArgumentKind.Unsupported" /> for another type.</returns>
    public static ArgumentKind GetKind(Type type)
    {
        return type switch
        {
            _ when type == typeof(ElementId) || typeof(Element).IsAssignableFrom(type) => ArgumentKind.ElementId,
            _ when type == typeof(Category) => ArgumentKind.CategoryId,
            _ when type == typeof(ForgeTypeId) => ArgumentKind.ForgeTypeId,
            _ when type == typeof(XYZ) => ArgumentKind.Vector,
            _ when type == typeof(UV) => ArgumentKind.Uv,
            _ => ArgumentKind.Unsupported
        };
    }

    /// <summary>
    ///     Checks whether a document contains the objects of a type.
    /// </summary>
    /// <param name="type">The type of the parameter.</param>
    /// <returns><see langword="true" /> for a category and each class of elements; otherwise, <see langword="false" />.</returns>
    public static bool IsDocumentObject(Type type)
    {
        return type == typeof(Category) || typeof(Element).IsAssignableFrom(type);
    }

    /// <summary>
    ///     Converts the text of an argument.
    /// </summary>
    /// <param name="text">The ID or the unique ID of an element, the ID of a category, the identifier of a <see cref="ForgeTypeId" />, or the coordinates with commas between them.</param>
    /// <param name="type">The type of the parameter.</param>
    /// <param name="document">The document of the elements.</param>
    /// <returns>The value, or <see langword="null" /> if the text doesn't describe a value of the type.</returns>
    public static object? Parse(string text, Type type, Document? document)
    {
        return GetKind(type) switch
        {
            ArgumentKind.ElementId when type == typeof(ElementId) => ParseElementId(text),
            ArgumentKind.ElementId when document is not null && FindElement(text, document) is { } element && type.IsInstanceOfType(element) => element,
            ArgumentKind.CategoryId when document is not null && ParseElementId(text) is { } categoryId => Category.GetCategory(document, categoryId),
            ArgumentKind.ForgeTypeId => new ForgeTypeId(text),
            ArgumentKind.Vector when ParseCoordinates(text) is [var x, var y, var z] => new XYZ(x, y, z),
            ArgumentKind.Uv when ParseCoordinates(text) is [var u, var v] => new UV(u, v),
            _ => null
        };
    }

    /// <summary>
    ///     Finds an element.
    /// </summary>
    /// <param name="text">The ID or the unique ID of the element.</param>
    /// <param name="document">The document of the element.</param>
    /// <returns>The element, or <see langword="null" /> if the document doesn't contain it.</returns>
    public static Element? FindElement(string text, Document document)
    {
        return ParseElementId(text) is { } elementId ? document.GetElement(elementId) : document.GetElement(text);
    }

    private static ElementId? ParseElementId(string text)
    {
        return long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) ? value.ToElementId() : null;
    }

    private static double[] ParseCoordinates(string text)
    {
        // Revit writes the coordinates of a point in parentheses
        var parts = (text is ['(', .., ')'] ? text[1..^1] : text).Split(',');
        var coordinates = new double[parts.Length];

        for (var i = 0; i < parts.Length; i++)
        {
            if (!double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out coordinates[i]))
            {
                return [];
            }
        }

        return coordinates;
    }
}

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

using System.Text.RegularExpressions;

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Creates the collections that a method receives as arguments.
/// </summary>
internal static class ArgumentCollection
{
    /// <summary>
    ///     The pattern of a comma outside parentheses.
    /// </summary>
    private const string SeparatorPattern = @"\s*,\s*(?![^(]*\))";

    /// <summary>
    ///     Finds the type of the items of a collection.
    /// </summary>
    /// <param name="type">The type of the parameter.</param>
    /// <returns>The type of the items, or <see langword="null" /> if the type is neither an array, a list, a set, nor one of their interfaces.</returns>
    public static Type? FindItemType(Type type)
    {
        if (type.IsArray)
        {
            return type.GetArrayRank() == 1 ? type.GetElementType() : null;
        }

        return type is { IsGenericType: true, ContainsGenericParameters: false } && type.GetGenericArguments() is [var itemType] && FindImplementation(type, itemType) is not null ? itemType : null;
    }

    /// <summary>
    ///     Splits the text of a collection.
    /// </summary>
    /// <param name="text">The texts of the items with commas between them.</param>
    /// <returns>The texts of the items. An empty text has no items.</returns>
    /// <remarks>A comma inside parentheses belongs to an item.</remarks>
    public static IReadOnlyList<string> Split(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? [] : Regex.Split(text.Trim(), SeparatorPattern);
    }

    /// <summary>
    ///     Creates a collection.
    /// </summary>
    /// <param name="type">The type for which <see cref="FindItemType" /> returned the type of the items.</param>
    /// <param name="items">The items.</param>
    /// <returns>The array, the list, or the set.</returns>
    public static object Create(Type type, Array items)
    {
        return type.IsArray ? items : Activator.CreateInstance(FindImplementation(type, type.GetGenericArguments()[0])!, [items])!;
    }

    private static Type? FindImplementation(Type type, Type itemType)
    {
        return Array.Find([typeof(List<>).MakeGenericType(itemType), typeof(HashSet<>).MakeGenericType(itemType)], type.IsAssignableFrom);
    }
}

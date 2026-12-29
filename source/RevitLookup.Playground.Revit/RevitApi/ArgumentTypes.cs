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
using System.Numerics;
using System.Text.RegularExpressions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;

namespace RevitLookup.Playground.Revit.RevitApi;

/// <summary>
///     Determines which texts the parameters of methods accept.
/// </summary>
/// <param name="catalog">The Revit API of the version.</param>
/// <remarks>The texts have the notation that the add-in accepts.</remarks>
internal sealed partial class ArgumentTypes(ApiCatalog catalog)
{
    private const string DocumentType = "Autodesk.Revit.DB.Document";
    private const string ElementType = "Autodesk.Revit.DB.Element";
    private const string NullText = "null";

    private static readonly Dictionary<string, Predicate<string>> Notations = new()
    {
        ["System.String"] = static _ => true,
        ["System.Boolean"] = static text => bool.TryParse(text, out _),
        ["System.Byte"] = IsNumber<byte>,
        ["System.SByte"] = IsNumber<sbyte>,
        ["System.Int16"] = IsNumber<short>,
        ["System.UInt16"] = IsNumber<ushort>,
        ["System.Int32"] = IsNumber<int>,
        ["System.UInt32"] = IsNumber<uint>,
        ["System.Int64"] = IsNumber<long>,
        ["System.UInt64"] = IsNumber<ulong>,
        ["System.Single"] = IsNumber<float>,
        ["System.Double"] = IsNumber<double>,
        ["System.Decimal"] = IsNumber<decimal>,
        ["System.Guid"] = static text => Guid.TryParse(text, out _),
        ["System.DateTime"] = static text => DateTime.TryParse(text, CultureInfo.InvariantCulture, out _),
        ["Autodesk.Revit.DB.ForgeTypeId"] = static _ => true,
        ["Autodesk.Revit.DB.ElementId"] = static text => text is NullText || IsNumber<long>(text),
        ["Autodesk.Revit.DB.Category"] = static text => text is NullText || IsNumber<long>(text),
        ["Autodesk.Revit.DB.XYZ"] = static text => text is NullText || HasCoordinates(text, count: 3),
        ["Autodesk.Revit.DB.UV"] = static text => text is NullText || HasCoordinates(text, count: 2)
    };

    /// <summary>
    ///     Determines whether a text describes a value of a parameter.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="text">The text.</param>
    /// <param name="document">The document of the object, or <see langword="null" />.</param>
    /// <param name="session">The session with the open documents.</param>
    /// <returns><see langword="true" /> if the parameter accepts the text; otherwise, <see langword="false" />.</returns>
    public bool Accepts(ApiParameter parameter, string text, SampleDocument? document, SampleSession session)
    {
        return parameter.Type switch
        {
            _ when text == parameter.DefaultValue => true,
            DocumentType => text is NullText || (text.Length == 0 ? document is not null : session.FindDocument(text) is not null),
            _ when FindItemType(parameter.Type) is { } itemType => text is NullText || SplitItems(text).All(item => AcceptsItem(itemType, item, document)),
            _ => AcceptsItem(parameter.Type, text, document)
        };
    }

    /// <summary>
    ///     Determines whether the text of a parameter identifies a document or an element.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns><see langword="true" /> if Revit has no object for a text that the parameter doesn't accept; otherwise, <see langword="false" />.</returns>
    public bool IsReference(ApiParameter parameter)
    {
        return parameter.Type is DocumentType || IsElement(FindItemType(parameter.Type) ?? parameter.Type, ElementType);
    }

    /// <summary>
    ///     Finds the names that a parameter or an item of its collection accepts.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <returns>The names, an empty list if no text describes a value of the type, or <see langword="null" /> for a type with another notation.</returns>
    public IReadOnlyList<string>? GetOptions(ApiParameter parameter)
    {
        var itemType = FindItemType(parameter.Type) ?? parameter.Type;

        if (catalog.GetEnumerationNames(itemType) is { } names)
        {
            return names;
        }

        return parameter.Type is DocumentType || Notations.ContainsKey(itemType) || IsElement(itemType, ElementType) ? null : [];
    }

    private bool AcceptsItem(string type, string text, SampleDocument? document)
    {
        if (Notations.TryGetValue(type, out var accepts))
        {
            return accepts(text);
        }

        return catalog.GetEnumerationNames(type) is { } names
            ? names.Contains(text)
            : text is NullText || document?.FindElement(text) is { } element && IsElement(element.Type, type);
    }

    private bool IsElement(string type, string baseType)
    {
        return catalog.GetHierarchy(type).Any(hierarchyType => hierarchyType.Name == baseType);
    }

    private static string? FindItemType(string type)
    {
        return CollectionPattern.Match(type) is { Success: true } match ? match.Groups["item"].Value : null;
    }

    private static string[] SplitItems(string text)
    {
        return string.IsNullOrWhiteSpace(text) ? [] : SeparatorPattern.Split(text.Trim());
    }

    private static bool IsNumber<TNumber>(string text) where TNumber : INumberBase<TNumber>
    {
        return TNumber.TryParse(text, CultureInfo.InvariantCulture, out _);
    }

    private static bool HasCoordinates(string text, int count)
    {
        // Revit writes the coordinates of a point in parentheses
        var coordinates = (text is ['(', .., ')'] ? text[1..^1] : text).Split(',');

        return coordinates.Length == count && coordinates.All(IsNumber<double>);
    }

    [GeneratedRegex(@"^(?:System\.Collections\.Generic\.(?:List|HashSet|IEnumerable|ICollection|IList|ISet|IReadOnlyCollection|IReadOnlyList|IReadOnlySet)`1\[(?<item>[\w.+]+)\]|(?<item>[\w.+]+)\[\])$")]
    private static partial Regex CollectionPattern { get; }

    /// <summary>
    ///     Gets the pattern of a comma between two items. The commas inside parentheses belong to an item.
    /// </summary>
    [GeneratedRegex(@"\s*,\s*(?![^(]*\))")]
    private static partial Regex SeparatorPattern { get; }
}

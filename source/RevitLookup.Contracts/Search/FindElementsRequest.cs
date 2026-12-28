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

namespace RevitLookup.Contracts.Search;

/// <summary>
///     Represents the conditions that an element meets.
/// </summary>
public sealed record FindElementsRequest
{
    /// <summary>
    ///     Gets or initializes the identifier of the document, or <see langword="null" /> for the active document.
    /// </summary>
    public string? DocumentId { get; init; }

    /// <summary>
    ///     Gets or initializes the text that the name of the element contains, or <see langword="null" /> for any name.
    /// </summary>
    /// <remarks>The name of a view contains its type, for example <c>Floor Plan: Level 1</c>.</remarks>
    public string? Text { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the category or of its <c>BuiltInCategory</c>, or <see langword="null" /> for any category.
    /// </summary>
    public string? Category { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the class in the Revit API, or <see langword="null" /> for any class.
    /// </summary>
    public string? Class { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the level, or <see langword="null" /> for any level.
    /// </summary>
    public string? Level { get; init; }

    /// <summary>
    ///     Gets or initializes a parameter that the element has with any value, or <see langword="null" /> for elements with any parameters.
    /// </summary>
    /// <remarks>The text is the name of the parameter, the name of its <c>BuiltInParameter</c>, or the GUID of a shared parameter.</remarks>
    public string? Parameter { get; init; }

    /// <summary>
    ///     Gets or initializes the comparisons of a parameter in the units of the project, for example <c>Length &gt; 5000</c>.
    /// </summary>
    /// <remarks>
    ///     <para>An element meets every comparison.</para>
    ///     <para>A comparison starts with the name of the parameter, the name of its <c>BuiltInParameter</c>, or the GUID of a shared parameter.</para>
    /// </remarks>
    public required IReadOnlyList<string> Conditions { get; init; }

    /// <summary>
    ///     Gets or initializes the number of elements before the requested part.
    /// </summary>
    public required int Skip { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of elements in the response.
    /// </summary>
    public required int Take { get; init; }
}

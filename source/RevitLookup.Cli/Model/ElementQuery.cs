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

using RevitLookup.Cli.Sessions;

namespace RevitLookup.Cli.Model;

/// <summary>
///     Represents the conditions of a search and the form of its result.
/// </summary>
internal sealed record ElementQuery
{
    /// <summary>
    ///     Gets or initializes the Revit and the document.
    /// </summary>
    public required ModelSelection Selection { get; init; }

    /// <summary>
    ///     Gets or initializes the text that the name of the element contains, or <see langword="null" /> for any name.
    /// </summary>
    public string? Text { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the category, or <see langword="null" /> for any category.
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
    ///     Gets or initializes the comparisons of a parameter in the units of the project.
    /// </summary>
    public required IReadOnlyList<string> Conditions { get; init; }

    /// <summary>
    ///     Gets or initializes the fields of the JSON, an empty list for the available fields, or <see langword="null" /> for a table.
    /// </summary>
    public required IReadOnlyList<string>? Fields { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of elements.
    /// </summary>
    public required int Limit { get; init; }
}

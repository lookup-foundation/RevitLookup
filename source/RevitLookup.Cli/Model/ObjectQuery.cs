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
///     Represents the paths of objects and the form of the result.
/// </summary>
internal sealed record ObjectQuery
{
    /// <summary>
    ///     Gets or initializes the Revit and the document.
    /// </summary>
    public required ModelSelection Selection { get; init; }

    /// <summary>
    ///     Gets or initializes the paths, for example <c>850211.WallType.Width</c>.
    /// </summary>
    public required IReadOnlyList<string> Paths { get; init; }

    /// <summary>
    ///     Gets or initializes the fields of the JSON, an empty list for the available fields, or <see langword="null" /> for a text.
    /// </summary>
    public required IReadOnlyList<string>? Fields { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of items of a list.
    /// </summary>
    public required int Limit { get; init; }
}

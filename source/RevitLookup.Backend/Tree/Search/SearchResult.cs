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

using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;

namespace RevitLookup.Backend.Tree.Search;

/// <summary>
///     Represents everything that a search in the tree found.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal sealed record SearchResult<TDocument> where TDocument : class
{
    /// <summary>
    ///     Gets or initializes the text of the search.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    ///     Gets or initializes the matches in each open document.
    /// </summary>
    public required IReadOnlyList<DocumentMatches<TDocument>> Documents { get; init; }

    /// <summary>
    ///     Gets or initializes the matching objects that the Revit API starts from, together with the level that contains them.
    /// </summary>
    public required IReadOnlyList<(EntryPoint EntryPoint, IReadOnlyList<EntryPoint> Level)> EntryPoints { get; init; }

    /// <summary>
    ///     Gets or initializes the object at the path that the text contains, or <see langword="null" /> if the text isn't a path.
    /// </summary>
    public InspectedSource<TDocument>? Value { get; init; }
}

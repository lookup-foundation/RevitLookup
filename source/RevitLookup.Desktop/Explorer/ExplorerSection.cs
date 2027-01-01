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

using RevitLookup.Desktop.Sections;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Represents a section with a tree and the content of this tree.
/// </summary>
internal sealed record ExplorerSection
{
    /// <summary>
    ///     Gets or initializes the section.
    /// </summary>
    public required Section Section { get; init; }

    /// <summary>
    ///     Gets or initializes the text of the empty search, which names what the search finds.
    /// </summary>
    public required string SearchPrompt { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the tree contains the open documents with their elements. The other tree contains only the running Revit.
    /// </summary>
    public required bool HasDocuments { get; init; }

    /// <summary>
    ///     Determines whether the tree can load its rows.
    /// </summary>
    /// <param name="documentIds">The identifiers of the open documents.</param>
    /// <returns><see langword="false" /> if the tree requires an open document and Revit has none; otherwise, <see langword="true" />.</returns>
    public bool CanLoad(IReadOnlyCollection<string> documentIds)
    {
        return !HasDocuments || documentIds.Count > 0;
    }
}

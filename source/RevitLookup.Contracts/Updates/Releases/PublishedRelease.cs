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

namespace RevitLookup.Contracts.Updates.Releases;

/// <summary>
///     Represents a release on GitHub.
/// </summary>
internal sealed record PublishedRelease
{
    /// <summary>
    ///     Gets or initializes the name of the tag.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the notes in Markdown.
    /// </summary>
    public required string Notes { get; init; }

    /// <summary>
    ///     Gets or initializes the time of the publication.
    /// </summary>
    public required DateTimeOffset PublishedAt { get; init; }

    /// <summary>
    ///     Gets or initializes the address of the page.
    /// </summary>
    public required string PageUrl { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the release is a preview.
    /// </summary>
    public required bool IsPreview { get; init; }

    /// <summary>
    ///     Gets or initializes the files.
    /// </summary>
    public required IReadOnlyList<PublishedFile> Files { get; init; }
}

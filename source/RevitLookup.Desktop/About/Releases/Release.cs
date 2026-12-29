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

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Represents a release with its notes.
/// </summary>
/// <param name="Name">The name of the release, which all versions of Revit share.</param>
internal sealed record Release(string Name)
{
    /// <summary>
    ///     Gets or initializes the notes in Markdown.
    /// </summary>
    public required string Notes { get; init; }

    /// <summary>
    ///     Gets or initializes the word below the name, or <see langword="null" /> for an earlier release.
    /// </summary>
    public string? Status { get; init; }
}

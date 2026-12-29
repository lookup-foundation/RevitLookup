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

using CommunityToolkit.Mvvm.ComponentModel;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Represents a release with its notes.
/// </summary>
/// <param name="name">The name of the release, which all versions of Revit share.</param>
/// <param name="notes">The notes in Markdown.</param>
internal sealed partial class Release(string name, string notes) : ObservableObject
{
    /// <summary>
    ///     Gets the name of the release.
    /// </summary>
    public string Name => name;

    /// <summary>
    ///     Gets the notes in Markdown.
    /// </summary>
    public string Notes => notes;

    /// <summary>
    ///     Gets or sets the word below the name, or <see langword="null" /> for a release that is neither installed nor offered.
    /// </summary>
    [ObservableProperty]
    public partial string? Status { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the notes are visible.
    /// </summary>
    [ObservableProperty]
    public partial bool IsExpanded { get; set; }
}

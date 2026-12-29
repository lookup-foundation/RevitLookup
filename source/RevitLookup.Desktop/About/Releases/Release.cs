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
using RevitLookup.Contracts.Updates;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Represents a release with its notes.
/// </summary>
/// <param name="release">The published release.</param>
internal sealed partial class Release(UpdateRelease release) : ObservableObject
{
    /// <summary>
    ///     Gets the name of the release, which all versions of Revit share.
    /// </summary>
    public string Name => release.Name;

    /// <summary>
    ///     Gets the date of the publication.
    /// </summary>
    public string Date { get; } = DateText.Format(release.PublishedAt.ToLocalTime());

    /// <summary>
    ///     Gets the notes in Markdown.
    /// </summary>
    public string Notes => release.Notes;

    /// <summary>
    ///     Gets or sets the word beside the name, or <see langword="null" /> for a release that is neither installed nor offered.
    /// </summary>
    [ObservableProperty]
    public partial string? Status { get; set; }
}

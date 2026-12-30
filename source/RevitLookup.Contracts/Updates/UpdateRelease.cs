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

namespace RevitLookup.Contracts.Updates;

/// <summary>
///     Represents a published release.
/// </summary>
public sealed record UpdateRelease
{
    /// <summary>
    ///     Gets or initializes the name of the release, which all versions of Revit share.
    /// </summary>
    /// <example><c>2027.1.0</c>.</example>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the version of RevitLookup in the installer, or <see langword="null" /> if the release has no installer for this version of Revit.
    /// </summary>
    /// <example><c>2021.6.0</c> for Revit 2021.</example>
    public string? Version { get; init; }

    /// <summary>
    ///     Gets or initializes the notes of the release in Markdown.
    /// </summary>
    public required string Notes { get; init; }

    /// <summary>
    ///     Gets or initializes the time of the publication.
    /// </summary>
    public required DateTimeOffset PublishedAt { get; init; }

    /// <summary>
    ///     Gets or initializes the address of the page of the release.
    /// </summary>
    public required string PageUrl { get; init; }

    /// <summary>
    ///     Gets or initializes the address of the installer, or <see langword="null" /> if RevitLookup can't update this installation.
    /// </summary>
    /// <remarks>The installer of a release can't update a bundle. An earlier release than the latest one has no address.</remarks>
    public string? DownloadUrl { get; init; }

    /// <summary>
    ///     Gets or initializes the size of the installer in bytes.
    /// </summary>
    public long? SizeBytes { get; init; }
}

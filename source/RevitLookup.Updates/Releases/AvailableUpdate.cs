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

using RevitLookup.Contracts.Updates;

namespace RevitLookup.Updates.Releases;

/// <summary>
///     Represents the releases that <see cref="ReleaseSelection" /> found for an installation.
/// </summary>
internal sealed record AvailableUpdate
{
    /// <summary>
    ///     Gets or initializes the releases from the latest one.
    /// </summary>
    public required IReadOnlyList<UpdateRelease> Releases { get; init; }

    /// <summary>
    ///     Gets or initializes the version in the installer of the latest release.
    /// </summary>
    public required ReleaseVersion Version { get; init; }

    /// <summary>
    ///     Gets or initializes the installer of the latest release, or <see langword="null" /> for a bundle.
    /// </summary>
    public PublishedFile? File { get; init; }
}

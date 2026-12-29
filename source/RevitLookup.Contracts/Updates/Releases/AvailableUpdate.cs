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
///     Represents the latest release for one version of Revit.
/// </summary>
internal sealed record AvailableUpdate
{
    /// <summary>
    ///     Gets or initializes the description of the release.
    /// </summary>
    public required UpdateRelease Release { get; init; }

    /// <summary>
    ///     Gets or initializes the installer, or <see langword="null" /> for a bundle.
    /// </summary>
    public PublishedFile? File { get; init; }

    /// <summary>
    ///     Determines whether the release is later than a version.
    /// </summary>
    /// <param name="version">The version.</param>
    /// <returns><see langword="true" /> if the release is later; otherwise, <see langword="false" />.</returns>
    public bool IsLaterThan(ReleaseVersion version)
    {
        return ReleaseVersion.TryParse(Release.Version, out var releaseVersion) && releaseVersion.CompareTo(version) > 0;
    }
}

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

using RevitLookup.Contracts.Updates.Installation;

namespace RevitLookup.Contracts.Updates.Releases;

/// <summary>
///     Selects the update for an installation from the published releases.
/// </summary>
internal static class ReleaseSelection
{
    private const string FilePrefix = "RevitLookup-";

    /// <summary>
    ///     Finds the latest release with an installer for a version of Revit.
    /// </summary>
    /// <param name="source">The source of the releases.</param>
    /// <param name="product">The installation.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous search.
    ///     The task result contains the latest release, or <see langword="null" /> if no release has an installer for this version of Revit.
    /// </returns>
    /// <remarks>
    ///     <para>A later release can contain no installer for an earlier version of Revit, therefore the search continues until a page contains one.</para>
    ///     <para>The search skips the previews and the files without a checksum.</para>
    /// </remarks>
    public static async Task<AvailableUpdate?> FindLatestAsync(IReleaseSource source, InstalledProduct product, CancellationToken cancellationToken)
    {
        // An installer of any kind shows that the bundle of the release supports this version of Revit
        var kind = product.Kind is InstallationKind.Bundle ? InstallationKind.SingleUser : product.Kind;
        var suffix = $"-{kind}.msi";

        await foreach (var page in source.ReadPagesAsync(cancellationToken).ConfigureAwait(false))
        {
            var latest = page
                .Where(static release => !release.IsPreview)
                .SelectMany(release => release.Files.Select(file => (Release: release, File: file, Version: FindVersion(file.Name, suffix))))
                .Where(candidate => candidate.File.Sha256 is not null && candidate.Version is { IsPreview: false } version && version.Major == product.Version.Major)
                .OrderByDescending(static candidate => candidate.Version)
                .FirstOrDefault();

            if (latest.File is not null)
            {
                return CreateUpdate(latest.Release, latest.File, latest.Version!.Value, product.Kind);
            }
        }

        return null;
    }

    private static ReleaseVersion? FindVersion(string fileName, string suffix)
    {
        if (!fileName.StartsWith(FilePrefix, StringComparison.Ordinal) || !fileName.EndsWith(suffix, StringComparison.Ordinal) || fileName.Length <= FilePrefix.Length + suffix.Length)
        {
            return null;
        }

        return ReleaseVersion.TryParse(fileName.AsSpan(FilePrefix.Length, fileName.Length - FilePrefix.Length - suffix.Length), out var version) ? version : null;
    }

    private static AvailableUpdate CreateUpdate(PublishedRelease release, PublishedFile file, ReleaseVersion version, InstallationKind kind)
    {
        var description = new UpdateRelease
        {
            Name = release.Name,
            Version = version.ToString(),
            Notes = release.Notes,
            PageUrl = release.PageUrl
        };

        return kind is InstallationKind.Bundle
            ? new AvailableUpdate { Release = description }
            : new AvailableUpdate { Release = description with { DownloadUrl = file.DownloadUrl, Size = file.Size }, File = file };
    }
}

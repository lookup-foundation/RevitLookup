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

using System.Globalization;
using RevitLookup.Contracts.Updates.Installation;

namespace RevitLookup.Contracts.Updates.Releases;

/// <summary>
///     Selects the update for an installation from the published releases.
/// </summary>
internal static class ReleaseSelection
{
    private const string FilePrefix = "RevitLookup-";
    private const int YearLength = 4;

    /// <summary>
    ///     Finds the latest release with an installer for a version of Revit and the releases before it.
    /// </summary>
    /// <param name="source">The source of the releases.</param>
    /// <param name="product">The installation.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous search.
    ///     The task result contains the releases, or <see langword="null" /> if no release has an installer for this version of Revit.
    /// </returns>
    /// <remarks>
    ///     <para>A later release can contain no installer for an earlier version of Revit, therefore the search continues until a page contains one.</para>
    ///     <para>The search skips the previews and the files without a checksum.</para>
    ///     <para>The releases before the latest one are on the same page. Their list ends with the year of the installed release, or with the year of the latest one if the page doesn't contain the installed release.</para>
    /// </remarks>
    public static async Task<AvailableUpdate?> FindLatestAsync(IReleaseSource source, InstalledProduct product, CancellationToken cancellationToken)
    {
        // An installer of any kind shows that the bundle of the release supports this version of Revit
        var kind = product.Kind is InstallationKind.Bundle ? InstallationKind.SingleUser : product.Kind;
        var suffix = $"-{kind}.msi";

        await foreach (var page in source.ReadPagesAsync(cancellationToken).ConfigureAwait(false))
        {
            var releases = page.Where(static release => !release.IsPreview).ToArray();
            var latest = releases
                .SelectMany(static release => release.Files.Select(file => (Release: release, File: file)))
                .Where(static candidate => candidate.File.Sha256 is not null)
                .Select(candidate => (candidate.Release, candidate.File, Version: FindVersion(candidate.File, suffix, product.Version.Major)))
                .Where(static candidate => candidate.Version is not null)
                .OrderByDescending(static candidate => candidate.Version)
                .FirstOrDefault();

            if (latest.Version is { } version)
            {
                var file = product.Kind is InstallationKind.Bundle ? null : latest.File;
                var descriptions = releases
                    .SkipWhile(release => release != latest.Release)
                    .Select(release => CreateDescription(release, release == latest.Release ? file : null, suffix, product.Version.Major))
                    .ToArray();

                return new AvailableUpdate { Releases = SelectYears(descriptions, product.Version), Version = version, File = file };
            }
        }

        return null;
    }

    private static ReleaseVersion? FindVersion(PublishedFile file, string suffix, int revitVersion)
    {
        var name = file.Name;
        if (!name.StartsWith(FilePrefix, StringComparison.Ordinal) || !name.EndsWith(suffix, StringComparison.Ordinal) || name.Length <= FilePrefix.Length + suffix.Length)
        {
            return null;
        }

        return ReleaseVersion.TryParse(name.AsSpan(FilePrefix.Length, name.Length - FilePrefix.Length - suffix.Length), out var version) && version.Major == revitVersion && !version.IsPreview ? version : null;
    }

    private static UpdateRelease CreateDescription(PublishedRelease release, PublishedFile? file, string suffix, int revitVersion)
    {
        return new UpdateRelease
        {
            Name = release.Name,
            Version = release.Files.Select(publishedFile => FindVersion(publishedFile, suffix, revitVersion)).Max()?.ToString(),
            Notes = release.Notes,
            PublishedAt = release.PublishedAt,
            PageUrl = release.PageUrl,
            DownloadUrl = file?.DownloadUrl,
            SizeBytes = file?.Size
        };
    }

    private static IReadOnlyList<UpdateRelease> SelectYears(UpdateRelease[] releases, ReleaseVersion installedVersion)
    {
        var installedIndex = Array.FindIndex(releases, release => release.Version == installedVersion.ToString());
        var firstYear = releases.Take(Math.Max(installedIndex, 0) + 1).Min(FindYear);

        return [.. releases.Where(release => !(FindYear(release) < firstYear))];
    }

    // A name without a year belongs to the year of its neighbors, as in the changelog
    private static int? FindYear(UpdateRelease release)
    {
        return release.Name.IndexOf('.') is YearLength && int.TryParse(release.Name.AsSpan(0, YearLength), NumberStyles.None, CultureInfo.InvariantCulture, out var year) ? year : null;
    }
}

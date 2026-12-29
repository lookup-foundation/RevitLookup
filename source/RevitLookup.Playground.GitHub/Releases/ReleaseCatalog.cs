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

using System.Security.Cryptography;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Playground.GitHub.Releases;

/// <summary>
///     Contains the releases of the emulated GitHub.
/// </summary>
internal static class ReleaseCatalog
{
    /// <summary>
    ///     The path of the page with the releases.
    /// </summary>
    public const string PagePath = "/lookup-foundation/RevitLookup/releases";

    /// <summary>
    ///     The size of an installer, which is the one of <c>RevitLookup-2027.0.4-SingleUser.msi</c> without its last digits.
    /// </summary>
    public const int InstallerSize = 4_900_000;

    // The content of an installer is zeros
    private static readonly string InstallerDigest = $"sha256:{Convert.ToHexStringLower(SHA256.HashData(new byte[InstallerSize]))}";

    private static readonly IReadOnlyList<(ReleaseVersion Version, DateOnly Date, string Notes)> Releases =
    [
        (NewVersion, new DateOnly(2026, 12, 14), ReleaseNotes.CreateList(NewVersion)),
        (FirstVersion, new DateOnly(2026, 11, 9), ReleaseNotes.CreateComplete(FirstVersion)),
        CreatePreviousRelease(minor: 9, new DateOnly(2026, 9, 28), ReleaseNotes.CreateWide),
        CreatePreviousRelease(minor: 8, new DateOnly(2026, 7, 6), ReleaseNotes.CreateGroups),
        CreatePreviousRelease(minor: 7, new DateOnly(2026, 5, 18), ReleaseNotes.CreateList),
        CreatePreviousRelease(minor: 6, new DateOnly(2026, 3, 2), static _ => string.Empty)
    ];

    /// <summary>
    ///     Gets the version of the first installation.
    /// </summary>
    /// <remarks>Every version of Revit has the same version of the emulated product.</remarks>
    public static ReleaseVersion FirstVersion => new(Major: 1, Minor: 0, Patch: 0, IsPreview: false);

    /// <summary>
    ///     Gets the version of the update.
    /// </summary>
    public static ReleaseVersion NewVersion => new(Major: 1, Minor: 1, Patch: 0, IsPreview: false);

    /// <summary>
    ///     Creates the published releases from the latest one.
    /// </summary>
    /// <param name="address">The address of the server, which also returns the files.</param>
    /// <param name="hasNewVersion"><see langword="true" /> to include <see cref="NewVersion" />; otherwise, <see langword="false" />.</param>
    /// <returns>The releases.</returns>
    public static IReadOnlyList<GitHubRelease> CreateReleases(string address, bool hasNewVersion)
    {
        return [.. Releases.Where(release => hasNewVersion || release.Version != NewVersion).Select(release => CreateRelease(address, release.Version, release.Date, release.Notes))];
    }

    private static (ReleaseVersion Version, DateOnly Date, string Notes) CreatePreviousRelease(int minor, DateOnly date, Func<ReleaseVersion, string> createNotes)
    {
        var version = new ReleaseVersion(Major: 0, minor, Patch: 0, IsPreview: false);

        return (version, date, createNotes(version));
    }

    private static GitHubRelease CreateRelease(string address, ReleaseVersion version, DateOnly date, string notes)
    {
        return new GitHubRelease
        {
            TagName = $"{version}",
            Body = notes,
            PublishedAt = new DateTimeOffset(date, new TimeOnly(hour: 12, minute: 0), TimeSpan.Zero),
            HtmlUrl = $"https://github.com{PagePath}/tag/{version}",
            Prerelease = false,
            Assets = [CreateInstaller(address, version, InstallationKind.MultiUser), CreateInstaller(address, version, InstallationKind.SingleUser)]
        };
    }

    private static GitHubAsset CreateInstaller(string address, ReleaseVersion version, InstallationKind kind)
    {
        var fileName = $"RevitLookup-{version}-{kind}.msi";

        return new GitHubAsset
        {
            Name = fileName,
            Size = InstallerSize,
            Digest = InstallerDigest,
            BrowserDownloadUrl = $"{address}{PagePath}/download/{version}/{fileName}"
        };
    }
}

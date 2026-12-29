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

using System.Runtime.CompilerServices;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Playground.Revit.Updates;

/// <summary>
///     Represents the releases on GitHub without a connection.
/// </summary>
/// <param name="timeProvider">The clock of the delays.</param>
internal sealed class EmulatedReleases(TimeProvider timeProvider) : IReleaseSource
{
    private const string RepositoryUrl = "https://github.com/lookup-foundation/RevitLookup/releases";

    /// <summary>
    ///     Gets the version of the first installation.
    /// </summary>
    /// <remarks>Every version of Revit has the same version of the emulated product.</remarks>
    public static ReleaseVersion FirstVersion { get; } = new(Major: 1, Minor: 0, Patch: 0, IsPreview: false);

    /// <summary>
    ///     Gets the version of the update.
    /// </summary>
    public static ReleaseVersion NewVersion { get; } = new(Major: 1, Minor: 1, Patch: 0, IsPreview: false);

    /// <summary>
    ///     Gets or sets a value indicating whether the list contains the update.
    /// </summary>
    public bool HasNewVersion { get; set; }

    /// <summary>
    ///     Gets or sets the time of a request and of a complete download.
    /// </summary>
    public TimeSpan Delay { get; set; }

    /// <summary>
    ///     Gets or sets the failure of the update.
    /// </summary>
    public UpdateErrorOption Error { get; set; }

    /// <inheritdoc />
    public async IAsyncEnumerable<IReadOnlyList<PublishedRelease>> ReadPagesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.Delay(Delay, timeProvider, cancellationToken);
        ThrowIfDisconnected();

        IReadOnlyList<PublishedRelease> releases =
        [
            CreateRelease(NewVersion, new DateOnly(2026, 12, 14), EmulatedNotes.CreateList),
            CreateRelease(FirstVersion, new DateOnly(2026, 11, 9), EmulatedNotes.CreateComplete),
            CreateRelease(new ReleaseVersion(Major: 0, Minor: 9, Patch: 0, IsPreview: false), new DateOnly(2026, 9, 28), EmulatedNotes.CreateWide),
            CreateRelease(new ReleaseVersion(Major: 0, Minor: 8, Patch: 0, IsPreview: false), new DateOnly(2026, 7, 6), EmulatedNotes.CreateGroups),
            CreateRelease(new ReleaseVersion(Major: 0, Minor: 7, Patch: 0, IsPreview: false), new DateOnly(2026, 5, 18), EmulatedNotes.CreateList),
            CreateRelease(new ReleaseVersion(Major: 0, Minor: 6, Patch: 0, IsPreview: false), new DateOnly(2026, 3, 2), static _ => string.Empty)
        ];

        yield return HasNewVersion ? releases : [.. releases.Skip(1)];
    }

    /// <inheritdoc />
    public Task<Stream> OpenAsync(PublishedFile file, CancellationToken cancellationToken)
    {
        ThrowIfDisconnected();

        return Task.FromResult<Stream>(new EmulatedPackage(() => Delay, Error is UpdateErrorOption.DamagedFile, timeProvider));
    }

    private void ThrowIfDisconnected()
    {
        if (Error is UpdateErrorOption.Connection)
        {
            throw new HttpRequestException("The emulated network is disconnected.");
        }
    }

    private static PublishedRelease CreateRelease(ReleaseVersion version, DateOnly date, Func<string, string> createNotes)
    {
        var name = version.ToString();

        return new PublishedRelease
        {
            Name = name,
            Notes = createNotes(name),
            PublishedAt = new DateTimeOffset(date, new TimeOnly(hour: 12, minute: 0), TimeSpan.Zero),
            PageUrl = $"{RepositoryUrl}/tag/{name}",
            IsPreview = false,
            Files = [CreateFile(InstallationKind.SingleUser), CreateFile(InstallationKind.MultiUser)]
        };

        PublishedFile CreateFile(InstallationKind kind)
        {
            var fileName = $"RevitLookup-{version}-{kind}.msi";

            return new PublishedFile
            {
                Name = fileName,
                Size = EmulatedPackage.Size,
                Sha256 = EmulatedPackage.Sha256,
                DownloadUrl = $"{RepositoryUrl}/download/{name}/{fileName}"
            };
        }
    }
}

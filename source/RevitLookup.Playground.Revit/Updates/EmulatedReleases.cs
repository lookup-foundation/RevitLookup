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
/// <param name="revitVersion">The year in the name of the Revit version.</param>
/// <param name="timeProvider">The clock of the delays.</param>
internal sealed class EmulatedReleases(int revitVersion, TimeProvider timeProvider) : IReleaseSource
{
    private const string RepositoryUrl = "https://github.com/lookup-foundation/RevitLookup/releases";

    private const string NewNotes = """
                                    ## New window

                                    The window opens in a separate process next to Revit.

                                    ## Command line and MCP

                                    - **revitlookup** reads a model from a terminal and from a script.
                                    - **MCP server** returns the same values to an agent.
                                    """;

    /// <summary>
    ///     Gets the version of the first installation.
    /// </summary>
    public ReleaseVersion FirstVersion { get; } = new(revitVersion, Minor: 0, Patch: 4, IsPreview: false);

    /// <summary>
    ///     Gets the version of the update.
    /// </summary>
    public ReleaseVersion NewVersion { get; } = new(revitVersion, Minor: 1, Patch: 0, IsPreview: false);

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

        var firstRelease = CreateRelease("2027.0.4", FirstVersion, notes: string.Empty);

        yield return HasNewVersion ? [CreateRelease("2027.1.0", NewVersion, NewNotes), firstRelease] : [firstRelease];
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

    private static PublishedRelease CreateRelease(string name, ReleaseVersion version, string notes)
    {
        return new PublishedRelease
        {
            Name = name,
            Notes = notes,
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

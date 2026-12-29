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
using System.Security.Cryptography;
using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Contracts.Tests.Updates;

/// <summary>
///     Represents the releases on GitHub without a connection.
/// </summary>
internal sealed class FakeReleaseSource : IReleaseSource
{
    /// <summary>
    ///     Gets the time of the publication of each release.
    /// </summary>
    public static DateTimeOffset PublicationTime { get; } = new(2027, 3, 9, 8, 30, 0, TimeSpan.Zero);

    /// <summary>
    ///     Gets the content of each installer.
    /// </summary>
    public static byte[] Content { get; } = [.. Enumerable.Range(0, 200_000).Select(static index => (byte)index)];

    /// <summary>
    ///     Gets or sets the pages of the releases from the latest one.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<PublishedRelease>> Pages { get; set; } = [];

    /// <summary>
    ///     Gets or sets the exception of the next requests, or <see langword="null" /> for a working connection.
    /// </summary>
    public Exception? Failure { get; set; }

    /// <summary>
    ///     Gets or sets the function that opens the stream of an installer.
    /// </summary>
    public Func<Stream> OpenContent { get; set; } = static () => new MemoryStream(Content);

    /// <summary>
    ///     Gets the number of the requested pages.
    /// </summary>
    public int PageRequestCount { get; private set; }

    /// <summary>
    ///     Gets the number of the opened installers.
    /// </summary>
    public int DownloadCount { get; private set; }

    /// <summary>
    ///     Creates a release.
    /// </summary>
    /// <param name="name">The name of the release.</param>
    /// <param name="fileNames">The names of its files.</param>
    /// <returns>The release, whose files have the checksum of <see cref="Content" />.</returns>
    public static PublishedRelease CreateRelease(string name, params string[] fileNames)
    {
        return new PublishedRelease
        {
            Name = name,
            Notes = $"The notes of {name}",
            PublishedAt = PublicationTime,
            PageUrl = $"https://example.com/releases/{name}",
            IsPreview = false,
            Files = [.. fileNames.Select(static fileName => new PublishedFile { Name = fileName, Size = Content.Length, Sha256 = Convert.ToHexStringLower(SHA256.HashData(Content)), DownloadUrl = $"https://example.com/{fileName}" })]
        };
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<IReadOnlyList<PublishedRelease>> ReadPagesAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var page in Pages)
        {
            await Task.CompletedTask;

            PageRequestCount++;
            ThrowIfFailed();

            yield return page;
        }

        ThrowIfFailed();
    }

    /// <inheritdoc />
    public Task<Stream> OpenAsync(PublishedFile file, CancellationToken cancellationToken)
    {
        DownloadCount++;
        ThrowIfFailed();

        return Task.FromResult(OpenContent());
    }

    private void ThrowIfFailed()
    {
        if (Failure is not null)
        {
            throw Failure;
        }
    }
}

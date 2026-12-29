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

using System.Text.Json.Serialization;
using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Cli.Updates;

/// <summary>
///     Represents a release in a response of GitHub.
/// </summary>
internal sealed record GitHubRelease
{
    private const string ChecksumPrefix = "sha256:";

    /// <summary>
    ///     Gets or initializes the name of the tag.
    /// </summary>
    public required string TagName { get; init; }

    /// <summary>
    ///     Gets or initializes the notes in Markdown, or <see langword="null" /> if the release has none.
    /// </summary>
    public string? Body { get; init; }

    /// <summary>
    ///     Gets or initializes the time of the publication.
    /// </summary>
    public required DateTimeOffset PublishedAt { get; init; }

    /// <summary>
    ///     Gets or initializes the address of the page.
    /// </summary>
    public required string HtmlUrl { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the release is a preview.
    /// </summary>
    public required bool Prerelease { get; init; }

    /// <summary>
    ///     Gets or initializes the files.
    /// </summary>
    public required IReadOnlyList<GitHubAsset> Assets { get; init; }

    /// <summary>
    ///     Creates the description of the release for the update.
    /// </summary>
    /// <returns>The release.</returns>
    public PublishedRelease ToPublishedRelease()
    {
        return new PublishedRelease
        {
            Name = TagName,
            Notes = Body ?? string.Empty,
            PublishedAt = PublishedAt,
            PageUrl = HtmlUrl,
            IsPreview = Prerelease,
            Files =
            [
                .. Assets.Select(static asset => new PublishedFile
                {
                    Name = asset.Name,
                    Size = asset.Size,
                    Sha256 = asset.Digest?.StartsWith(ChecksumPrefix, StringComparison.Ordinal) is true ? asset.Digest[ChecksumPrefix.Length..] : null,
                    DownloadUrl = asset.BrowserDownloadUrl
                })
            ]
        };
    }
}

/// <summary>
///     Represents a file of a release in a response of GitHub.
/// </summary>
internal sealed record GitHubAsset
{
    /// <summary>
    ///     Gets or initializes the name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the size in bytes.
    /// </summary>
    public required long Size { get; init; }

    /// <summary>
    ///     Gets or initializes the checksum with the name of its algorithm, or <see langword="null" /> for a file from the time before GitHub calculated it.
    /// </summary>
    public string? Digest { get; init; }

    /// <summary>
    ///     Gets or initializes the address of the file.
    /// </summary>
    public required string BrowserDownloadUrl { get; init; }
}

/// <summary>
///     Contains the generated metadata of the responses of GitHub.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower)]
[JsonSerializable(typeof(IReadOnlyList<GitHubRelease>))]
internal sealed partial class GitHubJsonContext : JsonSerializerContext;

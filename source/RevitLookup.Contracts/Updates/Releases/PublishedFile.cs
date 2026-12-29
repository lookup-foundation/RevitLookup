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
///     Represents a file of a release with the values that verify its download.
/// </summary>
internal sealed record PublishedFile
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
    ///     Gets or initializes the SHA-256 checksum in hexadecimal digits, or <see langword="null" /> if GitHub states none.
    /// </summary>
    /// <remarks>GitHub calculates the checksum of <see href="https://github.blog/changelog/2025-06-03-releases-now-expose-digests-for-release-assets/">each file that was uploaded since June 2025</see>.</remarks>
    public string? Sha256 { get; init; }

    /// <summary>
    ///     Gets or initializes the address of the file.
    /// </summary>
    public required string DownloadUrl { get; init; }
}

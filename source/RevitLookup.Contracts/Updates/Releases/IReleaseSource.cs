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
///     Defines a contract that reads the published releases and their files.
/// </summary>
/// <remarks>If the connection fails or the server returns an error, the members throw <see cref="HttpRequestException" />.</remarks>
internal interface IReleaseSource
{
    /// <summary>
    ///     Reads the releases from the latest one.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>The pages of the list. The source requests a page when the caller reads it.</returns>
    IAsyncEnumerable<IReadOnlyList<PublishedRelease>> ReadPagesAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Opens a file of a release.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous open operation.
    ///     The task result contains the stream, which the caller disposes.
    /// </returns>
    Task<Stream> OpenAsync(PublishedFile file, CancellationToken cancellationToken);
}

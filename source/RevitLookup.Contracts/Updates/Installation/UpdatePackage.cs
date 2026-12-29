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

using System.Buffers;
using System.Security.Cryptography;
using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Contracts.Updates.Installation;

/// <summary>
///     Downloads an installer and compares it with the size and the checksum of the release.
/// </summary>
internal static class UpdatePackage
{
    /// <summary>
    ///     The size of the buffer, which is the default of <see cref="Stream.CopyTo(Stream)" />.
    /// </summary>
    private const int BufferSize = 81920;

    /// <summary>
    ///     Determines whether a file has the size and the checksum of the release.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="file">The published file.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous comparison.
    ///     The task result is <see langword="true" /> if both values are equal; otherwise, <see langword="false" />.
    /// </returns>
    /// <remarks>A missing file and an inaccessible file are different from the release.</remarks>
    public static async Task<bool> MatchesAsync(string path, PublishedFile file, CancellationToken cancellationToken)
    {
        try
        {
            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, FileOptions.Asynchronous | FileOptions.SequentialScan);
            await using (stream.ConfigureAwait(false))
            {
                return stream.Length == file.Size && IsChecksum(file, await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false));
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    ///     Writes the content of a published file.
    /// </summary>
    /// <param name="source">The stream of the published file.</param>
    /// <param name="file">The published file.</param>
    /// <param name="path">The path of the complete file.</param>
    /// <param name="reportSize">The action that receives the number of downloaded bytes after each whole percent.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous download.</returns>
    /// <exception cref="InvalidDataException">The size or the checksum differs from the release.</exception>
    /// <exception cref="HttpRequestException">The connection closed.</exception>
    /// <remarks>The file has the extension <c>.partial</c> until both values are equal. A failed or canceled download deletes it.</remarks>
    public static async Task DownloadAsync(Stream source, PublishedFile file, string path, Action<long> reportSize, CancellationToken cancellationToken)
    {
        var partialPath = path + UpdateStore.PartialExtension;

        try
        {
            var destination = new FileStream(partialPath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, FileOptions.Asynchronous);
            await using (destination.ConfigureAwait(false))
            {
                await CopyAsync(source, destination, file, reportSize, cancellationToken).ConfigureAwait(false);
            }

            File.Move(partialPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(partialPath);
        }
    }

    private static async Task CopyAsync(Stream source, FileStream destination, PublishedFile file, Action<long> reportSize, CancellationToken cancellationToken)
    {
        using var checksum = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        var size = 0L;
        var reportedPercent = 0L;

        try
        {
            while (await ReadAsync(source, buffer, cancellationToken).ConfigureAwait(false) is > 0 and var count)
            {
                size += count;
                if (size > file.Size)
                {
                    throw new InvalidDataException("The download exceeds the size of the published file.");
                }

                checksum.AppendData(buffer, offset: 0, count);
                await destination.WriteAsync(buffer.AsMemory(0, count), cancellationToken).ConfigureAwait(false);

                if (size * 100 / file.Size > reportedPercent)
                {
                    reportedPercent = size * 100 / file.Size;
                    reportSize(size);
                }
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        if (size != file.Size || !IsChecksum(file, checksum.GetHashAndReset()))
        {
            throw new InvalidDataException("The download differs from the published file.");
        }
    }

    // A failed write is an IOException, too
    private static async Task<int> ReadAsync(Stream source, byte[] buffer, CancellationToken cancellationToken)
    {
        try
        {
            return await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
        }
        catch (IOException exception)
        {
            throw new HttpRequestException("The connection closed during the download.", exception);
        }
    }

    private static bool IsChecksum(PublishedFile file, byte[] checksum)
    {
        return string.Equals(Convert.ToHexString(checksum), file.Sha256, StringComparison.OrdinalIgnoreCase);
    }
}

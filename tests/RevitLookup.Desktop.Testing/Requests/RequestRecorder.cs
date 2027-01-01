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

using System.Text;
using System.Text.RegularExpressions;

namespace RevitLookup.Desktop.Testing.Requests;

/// <summary>
///     Represents the connection of a window process that records its requests.
/// </summary>
/// <param name="stream">The connection to the add-in.</param>
internal sealed partial class RequestRecorder(Stream stream) : Stream
{
    private readonly StringBuilder _requests = new();

    /// <inheritdoc />
    public override bool CanRead => stream.CanRead;

    /// <inheritdoc />
    public override bool CanSeek => false;

    /// <inheritdoc />
    public override bool CanWrite => stream.CanWrite;

    /// <inheritdoc />
    public override long Length => throw new NotSupportedException();

    /// <inheritdoc />
    public override long Position
    {
        get => throw new NotSupportedException();
        set => throw new NotSupportedException();
    }

    /// <summary>
    ///     Counts the requests of a method.
    /// </summary>
    /// <param name="method">The name in the protocol, for example <c>inspection/describe</c>.</param>
    /// <returns>The number of the requests since the start of the process.</returns>
    public int Count(string method)
    {
        lock (_requests)
        {
            return _requests.ToString().Split($"\"{method}\"").Length - 1;
        }
    }

    /// <summary>
    ///     Finds the objects that the window process released.
    /// </summary>
    /// <returns>The identifiers in the order of the requests, with a repeated one for each repeated release.</returns>
    public IReadOnlyList<string> GetReleasedIds()
    {
        lock (_requests)
        {
            return [..ReleasePattern.Matches(_requests.ToString()).SelectMany(static match => match.Groups["id"].Captures).Select(static capture => capture.Value)];
        }
    }

    /// <inheritdoc />
    public override void Write(byte[] buffer, int offset, int count)
    {
        Record(buffer.AsSpan(offset, count));
        stream.Write(buffer, offset, count);
    }

    /// <inheritdoc />
    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        return WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    /// <inheritdoc />
    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        Record(buffer.Span);

        return stream.WriteAsync(buffer, cancellationToken);
    }

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count)
    {
        return stream.Read(buffer, offset, count);
    }

    /// <inheritdoc />
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        return ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    /// <inheritdoc />
    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        return stream.ReadAsync(buffer, cancellationToken);
    }

    /// <inheritdoc />
    public override void Flush()
    {
        stream.Flush();
    }

    /// <inheritdoc />
    public override Task FlushAsync(CancellationToken cancellationToken)
    {
        return stream.FlushAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override long Seek(long offset, SeekOrigin origin)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public override void SetLength(long value)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            stream.Dispose();
        }

        base.Dispose(disposing);
    }

    [GeneratedRegex("""
                    "inspection/release","params":\[\{"objectIds":\[("(?<id>[^"]+)",?)*\]
                    """)]
    private static partial Regex ReleasePattern { get; }

    private void Record(ReadOnlySpan<byte> bytes)
    {
        lock (_requests)
        {
            _requests.Append(Encoding.UTF8.GetString(bytes));
        }
    }
}

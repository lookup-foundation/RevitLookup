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

namespace RevitLookup.Playground.Revit.Updates;

/// <summary>
///     Represents the content of an emulated installer during its download.
/// </summary>
/// <param name="getDelay">The function that returns the time of a complete download.</param>
/// <param name="isDamaged"><see langword="true" /> to change the first byte; otherwise, <see langword="false" />.</param>
/// <param name="timeProvider">The clock of the delay.</param>
internal sealed class EmulatedPackage(Func<TimeSpan> getDelay, bool isDamaged, TimeProvider timeProvider) : Stream
{
    /// <summary>
    ///     The size of <c>RevitLookup-2027.0.4-SingleUser.msi</c> without its last digits.
    /// </summary>
    public const int Size = 4_900_000;

    // The progress moves in each percent
    private const int PartSize = Size / 100;

    private long _position;

    /// <summary>
    ///     Gets the checksum of the content, which contains only zeros.
    /// </summary>
    public static string Sha256 { get; } = Convert.ToHexStringLower(SHA256.HashData(new byte[Size]));

    /// <inheritdoc />
    public override bool CanRead => true;

    /// <inheritdoc />
    public override bool CanSeek => false;

    /// <inheritdoc />
    public override bool CanWrite => false;

    /// <inheritdoc />
    public override long Length => Size;

    /// <inheritdoc />
    public override long Position
    {
        get => _position;
        set => throw new NotSupportedException();
    }

    /// <inheritdoc />
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        var part = buffer[..(int)Math.Min(Math.Min(buffer.Length, PartSize), Size - _position)];
        if (part.IsEmpty)
        {
            return 0;
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (getDelay() is { Ticks: > 0 } delay)
        {
            await Task.Delay(delay * part.Length / Size, timeProvider, cancellationToken);
        }

        part.Span.Clear();
        if (isDamaged && _position == 0)
        {
            part.Span[0] = byte.MaxValue;
        }

        _position += part.Length;

        return part.Length;
    }

    /// <inheritdoc />
    public override int Read(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public override void Flush()
    {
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
    public override void Write(byte[] buffer, int offset, int count)
    {
        throw new NotSupportedException();
    }
}

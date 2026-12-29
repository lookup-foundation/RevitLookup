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

namespace RevitLookup.Contracts.Connections;

/// <summary>
///     Allocates a separate array for each buffer.
/// </summary>
// StreamJsonRpc 2.26.154 can release the buffer of a closed connection twice, and a shared pool then returns it to two open connections.
// TODO: Delete the class after an update to a package with the correction of https://github.com/microsoft/vs-streamjsonrpc/issues/1605.
internal sealed class UnsharedMemoryPool : MemoryPool<byte>
{
    /// <summary>
    ///     Gets the pool of every connection.
    /// </summary>
    public static UnsharedMemoryPool Instance { get; } = new();

    /// <inheritdoc />
    public override int MaxBufferSize => int.MaxValue;

    /// <inheritdoc />
    public override IMemoryOwner<byte> Rent(int minBufferSize = -1)
    {
        // The default size of StreamPipeReaderOptions
        const int defaultBufferSize = 4096;

        return new ArrayOwner(new byte[minBufferSize is -1 ? defaultBufferSize : minBufferSize]);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
    }

    private sealed class ArrayOwner(byte[] array) : IMemoryOwner<byte>
    {
        /// <inheritdoc />
        public Memory<byte> Memory => array;

        /// <inheritdoc />
        public void Dispose()
        {
        }
    }
}

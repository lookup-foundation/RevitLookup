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

using System.IO.Pipelines;
using StreamJsonRpc;

namespace RevitLookup.Contracts.Connections;

/// <summary>
///     Writes and reads the messages of a connection in the format of the Language Server Protocol.
/// </summary>
/// <param name="stream">The stream to the other process, which the handler disposes.</param>
/// <param name="formatter">The formatter of the messages.</param>
internal sealed class ContractMessageHandler(Stream stream, IJsonRpcMessageFormatter formatter) : HeaderDelimitedMessageHandler(PipeWriter.Create(stream, new StreamPipeWriterOptions(leaveOpen: false)), PipeReader.Create(stream, new StreamPipeReaderOptions(UnsharedMemoryPool.Instance, leaveOpen: true)), formatter)
{
    /// <inheritdoc />
    protected override void DisposeWriter()
    {
        // Without an exception, the writer sends the pending message and waits until the other process reads it
        Writer?.Complete(new ObjectDisposedException(nameof(ContractMessageHandler)));
        base.DisposeWriter();
    }
}

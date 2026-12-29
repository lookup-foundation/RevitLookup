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

using System.IO.Pipes;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Pipes;

namespace RevitLookup.Cli.Tests;

/// <summary>
///     Represents a background process with a table that the test selects.
/// </summary>
internal sealed class TestBackground : IAsyncDisposable
{
    private readonly Task _connections;
    private readonly BackgroundInstance _instance;
    private readonly TaskCompletionSource _isServed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly CancellationTokenSource _stop = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="TestBackground" /> class.
    /// </summary>
    /// <param name="revitVersion">The version of Revit.</param>
    /// <param name="table">The table of each connection.</param>
    public TestBackground(string revitVersion, ISessionTable table)
    {
        var pipeName = BackgroundPipe.CreateName(revitVersion);
        _instance = BackgroundInstance.Acquire(pipeName, TimeSpan.Zero)!;
        _connections = AcceptAsync(pipeName, table);
    }

    /// <summary>
    ///     Gets the task that completes when the first client closes its connection.
    /// </summary>
    public Task Served => _isServed.Task;

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _connections;
        _instance.Dispose();
    }

    private async Task AcceptAsync(string pipeName, ISessionTable table)
    {
        var nextPipe = PipeServer.Create(pipeName, NamedPipeServerStream.MaxAllowedServerInstances);

        try
        {
            while (true)
            {
                await using var pipe = nextPipe;

                // Without a second pipe, the end of a connection rejects a client that waits for the next one
                nextPipe = PipeServer.Create(pipeName, NamedPipeServerStream.MaxAllowedServerInstances);
                await pipe.WaitForConnectionAsync(_stop.Token);

                using var connection = TableServer.Open(pipe, _ => table, updates: null, NullLogger.Instance);
                await connection.Completion.WaitAsync(_stop.Token);
                _isServed.TrySetResult();
            }
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            await nextPipe.DisposeAsync();
        }
    }
}

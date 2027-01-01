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
using RevitLookup.Cli.Background;
using RevitLookup.Contracts.Background;
using RevitLookup.Ipc.Background;
using RevitLookup.Ipc.Pipes;

namespace RevitLookup.Cli.Tests;

/// <summary>
///     Represents a background process with a registry that the test selects.
/// </summary>
internal sealed class FakeBackground : IAsyncDisposable
{
    private readonly Task _connections;
    private readonly TaskCompletionSource _firstClientDisconnected = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly BackgroundInstance _instance;
    private readonly CancellationTokenSource _stop = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="FakeBackground" /> class.
    /// </summary>
    /// <param name="revitVersion">The version of Revit.</param>
    /// <param name="registry">The registry of each connection.</param>
    public FakeBackground(string revitVersion, ISessionRegistry registry)
    {
        var pipeName = BackgroundPipeName.Create(revitVersion);
        _instance = BackgroundInstance.Acquire(pipeName, TimeSpan.Zero)!;
        _connections = AcceptAsync(pipeName, registry);
    }

    /// <summary>
    ///     Gets the task that completes when the first client closes its connection.
    /// </summary>
    public Task FirstClientDisconnected => _firstClientDisconnected.Task;

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _connections;
        _instance.Dispose();
    }

    private async Task AcceptAsync(string pipeName, ISessionRegistry registry)
    {
        var nextPipe = PipeServer.Create(pipeName, NamedPipeServerStream.MaxAllowedServerInstances);

        try
        {
            while (true)
            {
                await using var pipe = nextPipe;

                nextPipe = PipeServer.Create(pipeName, NamedPipeServerStream.MaxAllowedServerInstances);
                await pipe.WaitForConnectionAsync(_stop.Token);

                using var connection = SessionRegistryServer.Open(pipe, _ => registry, updates: null, NullLogger.Instance);
                await connection.Completion.WaitAsync(_stop.Token);
                _firstClientDisconnected.TrySetResult();
            }
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            await nextPipe.DisposeAsync();
        }
    }
}

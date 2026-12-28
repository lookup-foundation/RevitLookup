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
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Pipes;

namespace RevitLookup.Cli.Background;

/// <summary>
///     Accepts the add-ins and the commands on the pipe of the background process.
/// </summary>
/// <param name="pipeName">The name of the pipe.</param>
/// <param name="timeProvider">The clock of the timeouts.</param>
/// <param name="logger">The logger of the connections.</param>
internal sealed partial class BackgroundServer(string pipeName, TimeProvider timeProvider, ILogger logger)
{
    private static readonly TimeSpan AcceptRetryDelay = TimeSpan.FromSeconds(1);

    private readonly SessionTable _table = new();
    private NamedPipeServerStream? _nextPipe;

    /// <summary>
    ///     Accepts connections until five minutes after the last one.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to close all connections and to stop the server.</param>
    /// <returns>A task that represents the asynchronous work of the server.</returns>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var idleTimer = new IdleTimer(timeProvider);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, idleTimer.Elapsed);

        try
        {
            while (true)
            {
                try
                {
                    var pipe = await AcceptAsync(stop.Token);
                    _ = RunConnectionAsync(pipe, idleTimer, stop.Token);
                }
                catch (Exception exception) when (!stop.IsCancellationRequested)
                {
                    LogAcceptFailed(exception);
                    await Task.Delay(AcceptRetryDelay, timeProvider, stop.Token);
                }
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
        }
        finally
        {
            _nextPipe?.Dispose();
        }
    }

    private async Task<NamedPipeServerStream> AcceptAsync(CancellationToken stoppingToken)
    {
        var pipe = _nextPipe ?? CreatePipe();
        _nextPipe = null;

        try
        {
            // A client that connects during the start of another connection finds a free pipe
            _nextPipe = CreatePipe();
            await pipe.WaitForConnectionAsync(stoppingToken);

            return pipe;
        }
        catch
        {
            await pipe.DisposeAsync();
            throw;
        }
    }

    private async Task RunConnectionAsync(NamedPipeServerStream pipe, IdleTimer idleTimer, CancellationToken stoppingToken)
    {
        idleTimer.AddConnection();

        try
        {
            using var connection = TableServer.Open(pipe, connector => new TableConnection(_table, connector), logger);
            await using var stop = stoppingToken.Register(connection.Dispose);
            await connection.Completion;
        }
        finally
        {
            idleTimer.RemoveConnection();
        }
    }

    private NamedPipeServerStream CreatePipe()
    {
        return PipeServer.Create(pipeName, NamedPipeServerStream.MaxAllowedServerInstances);
    }

    [LoggerMessage(LogLevel.Error, "The pipe rejected a connection")]
    private partial void LogAcceptFailed(Exception exception);
}

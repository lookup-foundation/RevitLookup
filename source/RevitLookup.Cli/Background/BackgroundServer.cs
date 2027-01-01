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
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RevitLookup.Contracts.Background;
using RevitLookup.Ipc.Background;
using RevitLookup.Ipc.Pipes;
using RevitLookup.Updates;

namespace RevitLookup.Cli.Background;

/// <summary>
///     Accepts the add-ins and the commands on the pipe of the background process.
/// </summary>
/// <param name="options">The options with the Revit version.</param>
/// <param name="createRegistry">The function that creates the registry for a connection.</param>
/// <param name="timeProvider">The clock of the attempts.</param>
/// <param name="logger">The logger of the connections.</param>
/// <param name="updates">The update of RevitLookup, or <see langword="null" /> if the program is outside an installation.</param>
internal sealed partial class BackgroundServer(IOptions<BackgroundOptions> options, Func<IClientConnector, ISessionRegistry> createRegistry, TimeProvider timeProvider, ILogger<BackgroundServer> logger, UpdateService? updates = null) : BackgroundService
{
    private static readonly TimeSpan AcceptRetryDelay = TimeSpan.FromSeconds(1);

    private readonly string _pipeName = BackgroundPipeName.Create(options.Value.RevitVersion);
    private int _connectionCount;
    private NamedPipeServerStream? _nextPipe;

    /// <summary>
    ///     An event that is raised when <see cref="ConnectionCount" /> changes.
    /// </summary>
    public event EventHandler? ConnectionCountChanged;

    /// <summary>
    ///     Gets the number of the open connections.
    /// </summary>
    public int ConnectionCount => Volatile.Read(ref _connectionCount);

    /// <inheritdoc />
    /// <remarks>The method returns after the end of the last connection.</remarks>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LogStarted(logger, options.Value.RevitVersion);
        var connections = new List<Task>();

        try
        {
            while (true)
            {
                try
                {
                    var pipe = await AcceptAsync(stoppingToken);
                    connections.RemoveAll(static connection => connection.IsCompleted);
                    connections.Add(RunConnectionAsync(pipe, stoppingToken));
                }
                catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
                {
                    LogAcceptFailed(logger, exception);
                    await Task.Delay(AcceptRetryDelay, timeProvider, stoppingToken);
                }
            }
        }
        finally
        {
            _nextPipe?.Dispose();
            await Task.WhenAll(connections);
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

    private async Task RunConnectionAsync(NamedPipeServerStream pipe, CancellationToken stoppingToken)
    {
        Interlocked.Increment(ref _connectionCount);
        ConnectionCountChanged?.Invoke(this, EventArgs.Empty);

        try
        {
            await using (pipe)
            {
                using var connection = SessionRegistryServer.Open(pipe, createRegistry, updates, logger);
                await using var stop = stoppingToken.Register(connection.Dispose);
                await connection.Completion;
            }
        }
        catch (Exception exception)
        {
            LogConnectionFailed(logger, exception);
        }
        finally
        {
            Interlocked.Decrement(ref _connectionCount);
            ConnectionCountChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private NamedPipeServerStream CreatePipe()
    {
        return PipeServer.Create(_pipeName, NamedPipeServerStream.MaxAllowedServerInstances);
    }

    [LoggerMessage(LogLevel.Information, "The background process of Revit {RevitVersion} is started")]
    private static partial void LogStarted(ILogger logger, string revitVersion);

    [LoggerMessage(LogLevel.Error, "Connection of a client could not be accepted; the background process tries again")]
    private static partial void LogAcceptFailed(ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Error, "Connection to an add-in or a command failed; the background process closes it")]
    private static partial void LogConnectionFailed(ILogger logger, Exception exception);
}

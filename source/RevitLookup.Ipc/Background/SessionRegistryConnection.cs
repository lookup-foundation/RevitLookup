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

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates;
using RevitLookup.Ipc.Connections;
using RevitLookup.Ipc.Pipes;
using RevitLookup.Ipc.Processes;
using RevitLookup.Ipc.Updates;
using StreamJsonRpc;

namespace RevitLookup.Ipc.Background;

/// <summary>
///     Registers this Revit in the background process and connects the clients of the command line to the add-in.
/// </summary>
/// <param name="executablePath">The path of <c>RevitLookup.Cli</c>, which contains the background process.</param>
/// <param name="productFolderName">The name of the folder with the settings and the logs, which is a part of the name of the pipe.</param>
/// <param name="session">The session with the version and the open documents of Revit.</param>
/// <param name="createContracts">The function that creates the implementations of the contracts for one client. The thread pool calls it.</param>
/// <param name="timeProvider">The clock of the attempts and the failures.</param>
/// <param name="logger">The logger of the connections.</param>
/// <remarks>If the background process ends, the connection starts it again and repeats the request. After the third failure within five minutes, it only connects to a running process.</remarks>
public sealed partial class SessionRegistryConnection(string executablePath, string productFolderName, ISession session, Func<AddinContracts> createContracts, TimeProvider timeProvider, ILogger logger) : IDisposable
{
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan ReconnectInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ClientTimeout = TimeSpan.FromSeconds(10);

    private readonly ConcurrentDictionary<AddinServer, bool> _clients = new();
    private readonly RestartPolicy _restartPolicy = new(timeProvider);
    private readonly CancellationTokenSource _shutdown = new();
    private readonly UpdatesProxy _updates = new(StartTimeout, timeProvider);
    private bool _isStartAllowed = true;

    /// <summary>
    ///     Gets the update of RevitLookup, which the background process finds and installs.
    /// </summary>
    public IUpdates Updates => _updates;

    /// <summary>
    ///     Gets the identifier of the Revit process.
    /// </summary>
    internal int ProcessId { get; init; } = Environment.ProcessId;

    /// <summary>
    ///     Gets the identifier of the last background process that the connection started.
    /// </summary>
    internal int? BackgroundProcessId { get; private set; }

    /// <summary>
    ///     Registers this Revit until the cancellation or the disposal.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to end the registration.</param>
    /// <returns>A task that completes after the cancellation, after the disposal, or after the background process rejects the version of the protocol.</returns>
    /// <remarks>The log contains the cause of each failure.</remarks>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdown.Token);

        try
        {
            while (await TryRegisterAsync(cancellation.Token).ConfigureAwait(false))
            {
#if NET
                await Task.Delay(ReconnectInterval, timeProvider, cancellation.Token).ConfigureAwait(false);
#else
                await timeProvider.Delay(ReconnectInterval, cancellation.Token).ConfigureAwait(false);
#endif
            }
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
    }

    /// <inheritdoc />
    /// <remarks>The disposal closes the connections of the clients. The background process deletes this Revit from its registry.</remarks>
    public void Dispose()
    {
        _shutdown.Cancel();

        foreach (var client in _clients.Keys)
        {
            client.Dispose();
        }
    }

    private async Task<bool> TryRegisterAsync(CancellationToken cancellationToken)
    {
        try
        {
            var state = await ReadStateAsync(cancellationToken).ConfigureAwait(false);
            var pipe = await ConnectOrStartAsync(state.RevitVersion, cancellationToken).ConfigureAwait(false);
            if (pipe is null)
            {
                return true;
            }

            await RegisterAsync(pipe, cancellationToken).ConfigureAwait(false);
            LogConnectionClosed();
        }
        catch (RemoteInvocationException exception) when (exception.DeserializedErrorData is ProtocolMismatchError)
        {
            LogVersionMismatch(exception);

            return false;
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogConnectionFailed(exception);
        }

        if (_isStartAllowed && _restartPolicy.RecordFailure())
        {
            _isStartAllowed = false;
            LogStartsStopped(RestartPolicy.FailureLimit);
        }

        return true;
    }

    private async Task<Stream?> ConnectOrStartAsync(string revitVersion, CancellationToken cancellationToken)
    {
        var pipeName = BackgroundPipe.CreateName(revitVersion, productFolderName);

        if (BackgroundInstance.Exists(pipeName))
        {
            try
            {
                return await PipeClient.ConnectAsync(pipeName, ProbeTimeout, cancellationToken).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                // The process stops, and the next one waits for its end
            }
        }

        if (!_isStartAllowed)
        {
            return null;
        }

        if (UpdateInstallation.IsRunning(revitVersion))
        {
            _updates.ReportInstallation();

            return null;
        }

        BackgroundProcessId = IsolatedProcess.Start(executablePath, $"background {revitVersion}");
        LogStarted(BackgroundProcessId.Value);

        return await PipeClient.ConnectAsync(pipeName, StartTimeout, cancellationToken).ConfigureAwait(false);
    }

    private async Task RegisterAsync(Stream pipe, CancellationToken cancellationToken)
    {
        var changes = new SemaphoreSlim(initialCount: 1);
        IReadOnlyList<OpenDocument>? documents = null;

        using var client = SessionRegistryClient.Open(pipe, new ClientConnector(this), logger);
        session.StateChanged += OnSessionStateChanged;
        _updates.Connect(client.Updates);

        try
        {
            while (true)
            {
                var change = changes.WaitAsync(cancellationToken);
                if (await Task.WhenAny(change, client.Completion).ConfigureAwait(false) != change)
                {
                    return;
                }

                await change.ConfigureAwait(false);
                var state = await ReadStateAsync(cancellationToken).ConfigureAwait(false);

                if (documents is not null && documents.SequenceEqual(state.Documents))
                {
                    continue;
                }

                documents = state.Documents;
                var openSession = new OpenSession { ProcessId = ProcessId, RevitVersion = state.RevitVersion, Documents = documents };
                await client.Sessions.RegisterAsync(new RegisterSessionRequest { ProtocolVersion = ProtocolVersion.Current, Session = openSession }, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            session.StateChanged -= OnSessionStateChanged;
            _updates.Disconnect(client.Updates);
        }

        void OnSessionStateChanged(object? sender, SessionState eventArgs)
        {
            changes.Release();
        }
    }

    private Task<InitializeResult> ReadStateAsync(CancellationToken cancellationToken)
    {
        return session.InitializeAsync(new InitializeRequest { ProtocolVersion = ProtocolVersion.Current, ProductVersion = ProductVersion.Current }, cancellationToken);
    }

    private async Task ConnectClientAsync(string pipeName, CancellationToken cancellationToken)
    {
        var pipe = await PipeClient.ConnectAsync(pipeName, ClientTimeout, cancellationToken).ConfigureAwait(false);
        var client = AddinServer.Open(pipe, createContracts(), logger);

        _clients.TryAdd(client, value: true);
        _ = RemoveClosedAsync(client);

        if (_shutdown.IsCancellationRequested)
        {
            client.Dispose();
        }
    }

    private async Task RemoveClosedAsync(AddinServer client)
    {
        await client.Completion.ConfigureAwait(false);

        _clients.TryRemove(client, out _);
        client.Dispose();
    }

    [LoggerMessage(LogLevel.Information, "The background process {ProcessId} is started")]
    private partial void LogStarted(int processId);

    [LoggerMessage(LogLevel.Warning, "Connection to the background process closed; the add-in connects again")]
    private partial void LogConnectionClosed();

    [LoggerMessage(LogLevel.Warning, "Connection to the background process failed; the add-in connects again")]
    private partial void LogConnectionFailed(Exception exception);

    [LoggerMessage(LogLevel.Error, "Background process failed {FailureCount} times within five minutes; the add-in starts it again only after a restart of Revit")]
    private partial void LogStartsStopped(int failureCount);

    [LoggerMessage(LogLevel.Error, "Registration in the background process of another version failed; the command line does not find this Revit")]
    private partial void LogVersionMismatch(Exception exception);

    /// <summary>
    ///     Receives the requests of the background process.
    /// </summary>
    /// <param name="connection">The connection to the background process.</param>
    private sealed class ClientConnector(SessionRegistryConnection connection) : IClientConnector
    {
        /// <inheritdoc />
        public Task ConnectAsync(ConnectClientRequest request, CancellationToken cancellationToken)
        {
            return connection.ConnectClientAsync(request.PipeName, cancellationToken);
        }
    }
}

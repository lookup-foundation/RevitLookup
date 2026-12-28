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
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection;
using StreamJsonRpc;
using Windows.Win32;

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Represents the connection to the add-in, which determines the lifetime of the window process.
/// </summary>
/// <param name="connect">The function that opens the stream to the add-in.</param>
/// <param name="session">The session that receives the state of Revit.</param>
/// <param name="lifetime">The lifetime of the host, which ends with the connection.</param>
/// <param name="logger">The logger of the connection.</param>
internal sealed partial class AddinConnection(Func<CancellationToken, Task<Stream>> connect, RevitSession session, IHostApplicationLifetime lifetime, ILogger<AddinConnection> logger) : IHostedService, IDisposable
{
    private const string DocumentChangedEvent = "Autodesk.Revit.ApplicationServices.Application.DocumentChanged";

    private AddinClient? _client;

    /// <summary>
    ///     Gets the client with the contracts of the add-in.
    /// </summary>
    /// <exception cref="InvalidOperationException">The connection isn't open.</exception>
    public AddinClient Client => _client ?? throw new InvalidOperationException("The connection to the add-in isn't open.");

    /// <inheritdoc />
    /// <remarks>The task completes after the handshake.</remarks>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var stream = await connect(cancellationToken);

        // The client closes the pipe when Revit closes, also during the handshake
        var processId = FindProcessId(stream);
        var client = AddinClient.Open(stream, logger);
        _client = client;

        // Revit can send an event before the response of the handshake
        client.Session.StateChanged += (_, state) => session.Update(state);
        client.Session.WindowRequested += (_, request) => session.RequestWindow(request);
        client.Selection.Changed += (_, selection) => session.Update(selection);
        client.Events.Raised += (_, revitEvent) => OnEventRaised(client, revitEvent);

        var revit = await client.InitializeAsync(cancellationToken);
        session.Initialize(revit, processId);
        LogConnected(logger, revit.RevitVersion, revit.ProductVersion);

        _ = SubscribeToModelChangesAsync(client);
        _ = StopAfterAsync(client.Completion);
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        Dispose();

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _client?.Dispose();
    }

    private async Task SubscribeToModelChangesAsync(AddinClient client)
    {
        try
        {
            await client.Events.SubscribeAsync(new SubscribeRequest { Names = [DocumentChangedEvent] }, lifetime.ApplicationStopping);
        }
        catch (Exception exception) when (exception is RemoteRpcException or IOException or OperationCanceledException)
        {
            LogSubscriptionFailed(logger, exception);
        }
    }

    private void OnEventRaised(AddinClient client, RecordedEvent revitEvent)
    {
        if (revitEvent.Name is not DocumentChangedEvent)
        {
            return;
        }

        session.ReportModelChange();
        _ = ReleaseArgumentsAsync(client, revitEvent);
    }

    private async Task ReleaseArgumentsAsync(AddinClient client, RecordedEvent revitEvent)
    {
        try
        {
            await client.Inspection.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [revitEvent.ObjectId] }, lifetime.ApplicationStopping);
        }
        catch (Exception exception) when (exception is RemoteRpcException or IOException or OperationCanceledException)
        {
            LogReleaseFailed(logger, exception);
        }
    }

    private async Task StopAfterAsync(Task completion)
    {
        await completion;

        LogDisconnected(logger);
        lifetime.StopApplication();
    }

    private static int? FindProcessId(Stream stream)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(major: 6, minor: 0, build: 6000) || stream is not NamedPipeClientStream pipe)
        {
            return null;
        }

        return PInvoke.GetNamedPipeServerProcessId(pipe.SafePipeHandle, out var processId) ? (int)processId : null;
    }

    [LoggerMessage(LogLevel.Information, "Connected to Revit {RevitVersion} with RevitLookup {ProductVersion}")]
    private static partial void LogConnected(ILogger logger, string revitVersion, string productVersion);

    [LoggerMessage(LogLevel.Warning, "The window receives no changes of the model")]
    private static partial void LogSubscriptionFailed(ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Debug, "The arguments of an event remain open in Revit")]
    private static partial void LogReleaseFailed(ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Information, "Revit closed the connection")]
    private static partial void LogDisconnected(ILogger logger);
}

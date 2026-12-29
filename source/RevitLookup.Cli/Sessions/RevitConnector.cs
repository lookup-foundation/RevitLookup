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
using RevitLookup.Cli.Commands;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Pipes;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Cli.Sessions;

/// <summary>
///     Finds the open Revit processes and connects a command to one of them.
/// </summary>
/// <param name="findVersions">The function that returns the years of the versions with a background process, the latest one first.</param>
/// <param name="timeProvider">The clock of the time limit for a background process.</param>
internal sealed class RevitConnector(Func<IReadOnlyList<string>> findVersions, TimeProvider timeProvider)
{
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);
    private static readonly string TimeoutMessage = $"Revit took more than {ConnectTimeout.TotalSeconds} seconds to respond. Repeat the command, or restart Revit.";

    /// <summary>
    ///     Gets the message for a command that requires an open Revit.
    /// </summary>
    public static string ClosedMessage { get; } = CreateClosedMessage("Revit");

    /// <summary>
    ///     Reads the open Revit processes of each version in parallel.
    /// </summary>
    /// <param name="selectedVersion">The year to which the request is limited, if this version has an open Revit. Another text has no effect.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the open Revit processes, the latest version first.
    /// </returns>
    /// <remarks>The method starts no background process, because a version without one has no open Revit.</remarks>
    public async Task<IReadOnlyList<VersionSessions>> GetSessionsAsync(string? selectedVersion, CancellationToken cancellationToken)
    {
        var versions = findVersions();

        // A version that doesn't respond delays only the commands that require its list
        if (selectedVersion is not null && versions.Contains(selectedVersion))
        {
            var result = await ReadSessionsAsync(selectedVersion, cancellationToken);
            if (result.Sessions.Count > 0 || result.Failure is not null)
            {
                return [result];
            }
        }

        return await Task.WhenAll(versions.Select(version => ReadSessionsAsync(version, cancellationToken)));
    }

    /// <summary>
    ///     Connects to a Revit.
    /// </summary>
    /// <param name="session">The open Revit.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous connect operation.
    ///     The task result contains the connection before its handshake.
    /// </returns>
    /// <exception cref="CommandException">Revit is closed or doesn't respond.</exception>
    public async Task<AddinClient> ConnectAsync(OpenSession session, CancellationToken cancellationToken)
    {
        using var table = await OpenTableAsync(session.RevitVersion, cancellationToken) ?? throw new CommandException(CreateClosedMessage($"Revit {session.RevitVersion}"));
        var pipeName = $"RevitLookup.{Guid.NewGuid():N}";
        var pipe = PipeServer.Create(pipeName);

        try
        {
            await ConnectAsync(table, session.ProcessId, pipe, pipeName, cancellationToken);

            return AddinClient.Open(pipe, NullLogger.Instance);
        }
        catch
        {
            await pipe.DisposeAsync();
            throw;
        }
    }

    private static string CreateClosedMessage(string name)
    {
        return $"{name} is closed. Open Revit and repeat the command.";
    }

    private static async Task ConnectAsync(TableClient table, int processId, NamedPipeServerStream pipe, string pipeName, CancellationToken cancellationToken)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cancellation.CancelAfter(ConnectTimeout);

        try
        {
            var connection = pipe.WaitForConnectionAsync(cancellation.Token);
            await table.Sessions.ConnectAsync(new ConnectSessionRequest { ProcessId = processId, PipeName = pipeName }, cancellation.Token);
            await connection;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new CommandException(TimeoutMessage);
        }
    }

    private static async Task<TableClient?> OpenTableAsync(string revitVersion, CancellationToken cancellationToken)
    {
        var pipeName = BackgroundPipe.CreateName(revitVersion);
        if (!BackgroundInstance.Exists(pipeName))
        {
            return null;
        }

        try
        {
            var pipe = await PipeClient.ConnectAsync(pipeName, ProbeTimeout, cancellationToken);

            return TableClient.Open(pipe, connector: null, NullLogger.Instance);
        }
        catch (TimeoutException)
        {
            // The background process starts or stops. Its table is empty
            return null;
        }
    }

    private async Task<VersionSessions> ReadSessionsAsync(string revitVersion, CancellationToken cancellationToken)
    {
        try
        {
            using var table = await OpenTableAsync(revitVersion, cancellationToken);
            if (table is null)
            {
                return new VersionSessions(revitVersion, []);
            }

            // A canceled request waits for the response of the process, therefore the limit applies to the wait
            var result = await table.Sessions.ListAsync(new ListSessionsRequest { ProtocolVersion = ProtocolVersion.Current }, cancellationToken).WaitAsync(ConnectTimeout, timeProvider, cancellationToken);

            return new VersionSessions(revitVersion, result.Sessions);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            return new VersionSessions(revitVersion, [], exception is TimeoutException ? new CommandException(TimeoutMessage) : exception);
        }
    }
}

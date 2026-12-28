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
/// <param name="revitVersion">The year in the name of the Revit version, or <see langword="null" /> if the program has no add-in.</param>
internal sealed class RevitConnector(string? revitVersion)
{
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(10);

    private string RevitVersion => revitVersion ?? throw new CommandException($"The folder of this program has no add-in. Repair the installation of RevitLookup, or set {InstalledRevit.VersionVariable} to the year of Revit.");

    /// <summary>
    ///     Gets the message for a command that requires an open Revit.
    /// </summary>
    public string ClosedMessage => $"Revit {RevitVersion} is closed. Open Revit and repeat the command.";

    /// <summary>
    ///     Reads the open Revit processes.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the open Revit processes.
    /// </returns>
    public async Task<IReadOnlyList<OpenSession>> GetSessionsAsync(CancellationToken cancellationToken)
    {
        using var table = await OpenTableAsync(cancellationToken);

        return table is null ? [] : await GetSessionsAsync(table, cancellationToken);
    }

    /// <summary>
    ///     Connects to a Revit.
    /// </summary>
    /// <param name="selectSession">The function that selects one of the open Revit processes.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous connect operation.
    ///     The task result contains the connection before its handshake.
    /// </returns>
    /// <exception cref="CommandException">Revit is closed or doesn't respond.</exception>
    public async Task<AddinClient> ConnectAsync(Func<IReadOnlyList<OpenSession>, OpenSession> selectSession, CancellationToken cancellationToken)
    {
        using var table = await OpenTableAsync(cancellationToken) ?? throw new CommandException(ClosedMessage);
        var sessions = await GetSessionsAsync(table, cancellationToken);
        if (sessions.Count == 0)
        {
            throw new CommandException(ClosedMessage);
        }

        var processId = selectSession(sessions).ProcessId;
        var pipeName = $"RevitLookup.{Guid.NewGuid():N}";
        var pipe = PipeServer.Create(pipeName);

        try
        {
            await ConnectAsync(table, processId, pipe, pipeName, cancellationToken);

            return AddinClient.Open(pipe, NullLogger.Instance);
        }
        catch
        {
            await pipe.DisposeAsync();
            throw;
        }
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
            throw new CommandException($"Revit took more than {ConnectTimeout.TotalSeconds} seconds to respond. Repeat the command, or restart Revit.");
        }
    }

    private async Task<TableClient?> OpenTableAsync(CancellationToken cancellationToken)
    {
        var pipeName = BackgroundPipe.CreateName(RevitVersion);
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

    private static async Task<IReadOnlyList<OpenSession>> GetSessionsAsync(TableClient table, CancellationToken cancellationToken)
    {
        var result = await table.Sessions.ListAsync(new ListSessionsRequest { ProtocolVersion = ProtocolVersion.Current }, cancellationToken);

        return result.Sessions;
    }
}

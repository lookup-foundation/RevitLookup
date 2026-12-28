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

using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Cli.Background;

/// <summary>
///     Processes the requests of one add-in or one command.
/// </summary>
/// <param name="table">The table of all connections.</param>
/// <param name="connector">The connector of the add-in at the other end.</param>
/// <remarks>The end of the connection disposes the instance.</remarks>
internal sealed class TableConnection(SessionTable table, IClientConnector connector) : ISessionTable, IDisposable
{
    private int? _processId;

    /// <inheritdoc />
    public Task RegisterAsync(RegisterSessionRequest request, CancellationToken cancellationToken)
    {
        ThrowIfIncompatible(request.ProtocolVersion);

        _processId = request.Session.ProcessId;
        table.Write(request.Session, connector);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<ListSessionsResult> ListAsync(ListSessionsRequest request, CancellationToken cancellationToken)
    {
        ThrowIfIncompatible(request.ProtocolVersion);

        return Task.FromResult(new ListSessionsResult { Sessions = table.GetSessions() });
    }

    /// <inheritdoc />
    public Task ConnectAsync(ConnectSessionRequest request, CancellationToken cancellationToken)
    {
        var addin = table.FindConnector(request.ProcessId) ?? throw new ContractException(new NotFoundError { MissingPart = $"{request.ProcessId}" });

        return addin.ConnectAsync(new ConnectClientRequest { PipeName = request.PipeName }, cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_processId is { } processId)
        {
            table.Delete(processId, connector);
        }
    }

    private static void ThrowIfIncompatible(string protocolVersion)
    {
        if (!ProtocolVersion.IsCompatible(protocolVersion))
        {
            throw new ContractException(new ProtocolMismatchError
            {
                ProtocolVersion = ProtocolVersion.Current,
                ProductVersion = ProductVersion.Current
            });
        }
    }
}

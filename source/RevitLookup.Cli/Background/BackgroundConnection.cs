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
using RevitLookup.Contracts.Updates;

namespace RevitLookup.Cli.Background;

/// <summary>
///     Processes the requests of one add-in or one command.
/// </summary>
/// <param name="registry">The registry of all connections.</param>
/// <param name="updates">The update of RevitLookup, or <see langword="null" /> if the program is outside an installation.</param>
/// <param name="connector">The connector of the add-in at the other end.</param>
/// <remarks>The end of the connection disposes the instance.</remarks>
internal sealed class BackgroundConnection(SessionRegistry registry, IUpdates? updates, IClientConnector connector) : ISessionRegistry, IDisposable
{
    private int? _processId;

    /// <inheritdoc />
    /// <remarks>The first registration of a Revit starts the search for an update.</remarks>
    public async Task RegisterAsync(RegisterSessionRequest request, CancellationToken cancellationToken)
    {
        ThrowIfIncompatible(request.ProtocolVersion);

        var isFirst = _processId is null;
        _processId = request.Session.ProcessId;
        registry.Write(request.Session, connector);

        if (isFirst && updates is not null)
        {
            await updates.CheckAsync(cancellationToken);
        }
    }

    /// <inheritdoc />
    public Task<ListSessionsResult> ListAsync(ListSessionsRequest request, CancellationToken cancellationToken)
    {
        ThrowIfIncompatible(request.ProtocolVersion);

        return Task.FromResult(new ListSessionsResult { Sessions = registry.GetSessions() });
    }

    /// <inheritdoc />
    public Task ConnectAsync(ConnectSessionRequest request, CancellationToken cancellationToken)
    {
        var addin = registry.FindConnector(request.ProcessId) ?? throw new ContractException(new NotFoundError { MissingPart = $"{request.ProcessId}" });

        return addin.ConnectAsync(new ConnectClientRequest { PipeName = request.PipeName }, cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_processId is { } processId)
        {
            registry.Delete(processId, connector);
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

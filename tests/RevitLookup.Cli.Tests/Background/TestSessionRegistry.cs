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

namespace RevitLookup.Cli.Tests.Background;

/// <summary>
///     Represents a registry whose list the test selects and whose Revit processes don't connect to a command.
/// </summary>
/// <param name="listSessions">The function that returns the list.</param>
internal sealed class TestSessionRegistry(Func<Task<ListSessionsResult>> listSessions) : ISessionRegistry
{
    /// <inheritdoc />
    public Task RegisterAsync(RegisterSessionRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public Task<ListSessionsResult> ListAsync(ListSessionsRequest request, CancellationToken cancellationToken)
    {
        return listSessions();
    }

    /// <inheritdoc />
    public Task ConnectAsync(ConnectSessionRequest request, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

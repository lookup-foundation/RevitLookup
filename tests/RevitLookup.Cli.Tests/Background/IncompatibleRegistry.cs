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

namespace RevitLookup.Cli.Tests.Background;

/// <summary>
///     Represents the registry of a background process with another major version of the protocol.
/// </summary>
/// <param name="protocolVersion">The version of the protocol.</param>
/// <param name="productVersion">The version of RevitLookup.</param>
internal sealed class IncompatibleRegistry(string protocolVersion, string productVersion) : ISessionRegistry
{
    /// <inheritdoc />
    public Task RegisterAsync(RegisterSessionRequest request, CancellationToken cancellationToken)
    {
        throw CreateException();
    }

    /// <inheritdoc />
    public Task<ListSessionsResult> ListAsync(ListSessionsRequest request, CancellationToken cancellationToken)
    {
        throw CreateException();
    }

    /// <inheritdoc />
    public Task ConnectAsync(ConnectSessionRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    private ContractException CreateException()
    {
        return new ContractException(new ProtocolMismatchError { ProtocolVersion = protocolVersion, ProductVersion = productVersion });
    }
}

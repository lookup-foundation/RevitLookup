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

using RevitLookup.Cli.Background;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Cli.Tests.Background;

internal sealed class BackgroundConnectionTests : IClientConnector, IDisposable
{
    private const string OtherProtocolVersion = "2.0";

    private readonly BackgroundConnection _connection;
    private readonly ProtocolMismatchError _expectedError = new() { ProtocolVersion = ProtocolVersion.Current, ProductVersion = ProductVersion.Current };
    private readonly SessionRegistry _registry = new();

    public BackgroundConnectionTests()
    {
        _connection = new BackgroundConnection(_registry, updates: null, this);
    }

    [Test]
    public async Task Register_DifferentMajorVersion_IsRejected(CancellationToken cancellationToken)
    {
        // Arrange
        var request = new RegisterSessionRequest { ProtocolVersion = OtherProtocolVersion, Session = new OpenSession { ProcessId = 100, RevitVersion = "2027", Documents = [] } };

        // Act
        var exception = await Assert.That(async () => await _connection.RegisterAsync(request, cancellationToken)).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(_expectedError);
        await Assert.That(_registry.GetSessions()).IsEmpty();
    }

    [Test]
    public async Task List_DifferentMajorVersion_IsRejected(CancellationToken cancellationToken)
    {
        // Act
        var exception = await Assert.That(async () => await _connection.ListAsync(new ListSessionsRequest { ProtocolVersion = OtherProtocolVersion }, cancellationToken)).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(_expectedError);
    }

    /// <inheritdoc />
    public Task ConnectAsync(ConnectClientRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _connection.Dispose();
    }
}

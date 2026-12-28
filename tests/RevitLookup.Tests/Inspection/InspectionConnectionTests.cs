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

using Microsoft.Extensions.Logging.Abstractions;
using Nerdbank.Streams;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Tests.Inspection.Model;

namespace RevitLookup.Tests.Inspection;

internal sealed class InspectionConnectionTests : IDisposable
{
    private readonly InspectionClient _addin = new();
    private readonly AddinClient _client;
    private readonly AddinServer _server;
    private readonly SampleWall _wall;

    public InspectionConnectionTests()
    {
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();
        _server = AddinServer.Open(addinStream, new AddinContracts { Session = new FakeSession(), Inspection = _addin.Inspection }, NullLogger.Instance);
        _client = AddinClient.Open(clientStream, NullLogger.Instance);
        _wall = _addin.Document.Add(new SampleWall { Id = 42, Name = "Partition" });
    }

    public void Dispose()
    {
        _client.Dispose();
        _server.Dispose();
        _addin.Dispose();
    }

    [Test]
    public async Task Open_FromAnotherProcess_ReturnsTheObject(CancellationToken cancellationToken)
    {
        // Act
        var request = _client.Inspection.OpenAsync(new OpenObjectRequest { Path = "42" }, cancellationToken);
        await WaitForPostAsync(cancellationToken);
        _addin.RevitThread.RunAll();

        // Assert
        await Assert.That((await request).Name).IsEqualTo("Partition");
    }

    [Test]
    public async Task Evaluate_ClosedConnection_CallsNoMember(CancellationToken cancellationToken)
    {
        // Arrange
        var opened = _client.Inspection.OpenAsync(new OpenObjectRequest { Path = "42" }, cancellationToken);
        await WaitForPostAsync(cancellationToken);
        _addin.RevitThread.RunAll();
        var wall = await opened;

        var request = _client.Inspection.EvaluateAsync(new EvaluateMemberRequest { ObjectId = wall.ObjectId, MemberName = nameof(SampleWall.Demolish), Arguments = [], IsInTransaction = false }, cancellationToken);
        await WaitForPostAsync(cancellationToken);

        // Act
        _client.Dispose();
        await Assert.That(async () => await request).Throws<StreamJsonRpc.ConnectionLostException>();
        await WaitForReleaseAsync(cancellationToken);
        _addin.RevitThread.RunAll();

        // Assert
        await Assert.That(_wall.DemolishCount).IsEqualTo(0);
        await Assert.That(_addin.RevitThread.HasPostedAction).IsFalse();
    }

    [Test]
    public async Task Open_DialogInRevit_FailsWithItsReason(CancellationToken cancellationToken)
    {
        // Arrange
        _addin.RevitThread.WaitReason = WaitReason.DialogOpen;

        // Act
        var request = _client.Inspection.OpenAsync(new OpenObjectRequest { Path = "42" }, cancellationToken);
        await WaitForPostAsync(cancellationToken);
        _addin.TimeProvider.Advance(TimeSpan.FromSeconds(30));

        // Assert
        var exception = await Assert.That(async () => await request).Throws<StreamJsonRpc.RemoteInvocationException>();
        await Assert.That(exception!.DeserializedErrorData).IsEqualTo(new RequestTimeoutError { WaitReason = WaitReason.DialogOpen });
    }

    private async Task WaitForPostAsync(CancellationToken cancellationToken)
    {
        while (!_addin.RevitThread.HasPostedAction)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        }
    }

    private async Task WaitForReleaseAsync(CancellationToken cancellationToken)
    {
        while (_addin.Inspection.OpenObjectCount > 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        }
    }

    /// <summary>
    ///     Represents a session without documents.
    /// </summary>
    private sealed class FakeSession : ISession
    {
        /// <inheritdoc />
        public event EventHandler<SessionState>? StateChanged
        {
            add { }
            remove { }
        }

        /// <inheritdoc />
        public event EventHandler<WindowRequest>? WindowRequested
        {
            add { }
            remove { }
        }

        /// <inheritdoc />
        public Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}

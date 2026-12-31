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

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Nerdbank.Streams;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Backend.Tests.Inspection;

internal sealed class InspectionConnectionTests : IDisposable
{
    private readonly InspectionClient _addin = new();
    private readonly AddinClient _client;
    private readonly ObjectRegistry<SampleDocument> _objects;
    private readonly AddinServer _server;
    private readonly SampleWall _wall;

    public InspectionConnectionTests()
    {
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();
        var connection = _addin.Connect();
        _objects = connection.ServiceProvider.GetRequiredService<ObjectRegistry<SampleDocument>>();
        _server = AddinServer.Open(addinStream, new AddinContracts { Session = new FakeSession(), Inspection = connection.ServiceProvider.GetRequiredService<IInspection>(), Owner = connection }, NullLogger.Instance);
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

        var request = _client.Inspection.EvaluateAsync(new EvaluateMemberRequest { ObjectId = wall.ObjectId, MemberName = nameof(SampleWall.Demolish), Arguments = [], IsInTransaction = false, MaxItemCount = 3, MaxTextLength = 1000 }, cancellationToken);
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
        while (_objects.Count > 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        }
    }
}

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
using RevitLookup.Backend.Sessions;
using RevitLookup.Backend.Tests.Inspection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Ipc.Connections;
using RevitLookup.Testing.Sessions;

namespace RevitLookup.Backend.Tests.Sessions;

internal sealed class WindowSessionTests : IDisposable
{
    private readonly InspectionClient _addin = new();
    private readonly AddinClient _client;
    private readonly AddinServer _server;
    private readonly FakeSession _revitSession = new();
    private readonly WindowSession<SampleDocument> _session;

    public WindowSessionTests()
    {
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();
        _session = new WindowSession<SampleDocument>(_revitSession, _addin.Objects);
        _server = AddinServer.Open(addinStream, new AddinContracts { Session = _session, Inspection = _addin.Inspection }, NullLogger.Instance);
        _client = AddinClient.Open(clientStream, NullLogger.Instance);
    }

    public void Dispose()
    {
        _client.Dispose();
        _server.Dispose();
        _addin.Dispose();
    }

    [Test]
    public async Task RequestWindow_OpenObject_SendsDocumentAndObjectThatWindowDescribes(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = _addin.Document.Add(new SampleWall { Id = 42, Name = "Partition" });
        var completion = new TaskCompletionSource<WindowRequest>(TaskCreationOptions.RunContinuationsAsynchronously);
        _client.Session.WindowRequested += (_, request) => completion.TrySetResult(request);

        // Act
        var objectIds = await _addin.CompleteAsync(_session.OpenAsync(_ => [_addin.Objects.CreateSource(wall, _addin.Document)], cancellationToken));
        _session.RequestWindow(_addin.Document.Id, objectIds);
        var windowRequest = await completion.Task.WaitAsync(cancellationToken);

        // Assert
        var description = await _addin.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = windowRequest.ObjectIds }, cancellationToken));
        await Assert.That(windowRequest.DocumentId).IsEqualTo(_addin.Document.Id);
        await Assert.That(description.Objects.Single().Name).IsEqualTo("Partition");
    }

    [Test]
    public async Task GetConfiguration_FromAnotherProcess_ReturnsPathsOfRevit(CancellationToken cancellationToken)
    {
        // Act
        var configuration = await _client.Session.GetConfigurationAsync(cancellationToken);

        // Assert
        await Assert.That(configuration).IsEqualTo(_revitSession.Configuration);
    }

    [Test]
    public async Task UnitsChanged_RaisedByRevit_IsRaisedInWindow(CancellationToken cancellationToken)
    {
        // Arrange
        var document = new OpenDocument { Id = "d:1", Name = "House", IsActive = true };
        var completion = new TaskCompletionSource<OpenDocument>(TaskCreationOptions.RunContinuationsAsynchronously);
        _client.Session.UnitsChanged += (_, changedDocument) => completion.TrySetResult(changedDocument);

        // Act
        _revitSession.ChangeUnits(document);
        var changedDocument = await completion.Task.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(changedDocument).IsEqualTo(document);
    }
}

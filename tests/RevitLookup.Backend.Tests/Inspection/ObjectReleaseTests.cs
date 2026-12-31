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

using System.Runtime.CompilerServices;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection;

internal sealed class ObjectReleaseTests : IDisposable
{
    private readonly InspectionClient _client = new();

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task Read_DeletedElement_FailsUntilTheElementReturns(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = _client.Document.Add(new SampleWall { Id = 42, Name = "Partition" });
        var description = await _client.OpenAsync("42", cancellationToken);

        // Act
        _client.Document.Elements.Remove(wall.Id);
        var exception = await Assert.That(async () => await _client.ReadAsync(description.ObjectId, ["Name"], cancellationToken)).Throws<ContractException>();
        _client.Document.Add(new SampleWall { Id = 42, Name = "Restored" });
        var members = await _client.ReadAsync(description.ObjectId, ["Name"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((exception!.Error as ObjectDeletedError)?.ObjectIds).IsEquivalentTo([description.ObjectId]);
            await Assert.That(members[0].Value).IsEqualTo(new TextValue { Text = "Restored" });
        }
    }

    [Test]
    public async Task Read_InvalidObject_FailsWithObjectDeleted(CancellationToken cancellationToken)
    {
        // Arrange
        var layer = new SampleLayer("Brick", 0.4);
        _client.Document.Add(new SampleWallType { Id = 7, Layers = { layer } });
        var description = await _client.OpenAsync("7.Layers[0]", cancellationToken);
        layer.IsValid = false;

        // Act
        var exception = await Assert.That(async () => await _client.ReadAsync(description.ObjectId, ["Name"], cancellationToken)).Throws<ContractException>();

        // Assert
        await Assert.That((exception!.Error as ObjectDeletedError)?.ObjectIds).IsEquivalentTo([description.ObjectId]);
    }

    [Test]
    public async Task Describe_SeveralDeletedElements_NamesAllOfThem(CancellationToken cancellationToken)
    {
        // Arrange
        var objectIds = new List<string>();

        for (var elementId = 1; elementId <= 5; elementId++)
        {
            _client.Document.Add(new SampleWall { Id = elementId });
            objectIds.Add((await _client.OpenAsync($"{elementId}", cancellationToken)).ObjectId);
        }

        _client.Document.Elements.Remove(2);
        _client.Document.Elements.Remove(4);

        // Act
        var exception = await Assert.That(async () => await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = objectIds }, cancellationToken))).Throws<ContractException>();

        // Assert
        await Assert.That((exception!.Error as ObjectDeletedError)?.ObjectIds).IsEquivalentTo([objectIds[1], objectIds[3]], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Read_ClosedDocument_FailsWithDocumentClosed(CancellationToken cancellationToken)
    {
        // Arrange
        var link = _client.Model.OpenDocument("d:2");
        _client.Document.Add(new SampleWall { Id = 42 });
        link.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.4) } });
        var wall = await _client.OpenAsync("42", cancellationToken);
        var layer = await _client.OpenAsync("7.Layers[0]", cancellationToken, "d:2");

        // Act
        _client.Model.CloseDocument(link);

        // Assert
        var readException = await Assert.That(async () => await _client.ReadAsync(layer.ObjectId, null, cancellationToken)).Throws<ContractException>();
        var membersException = await Assert.That(async () => await _client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = layer.ObjectId, Filter = new MemberFilter() }, cancellationToken)).Throws<ContractException>();

        using (Assert.Multiple())
        {
            await Assert.That(readException!.Error).IsEqualTo(new DocumentClosedError());
            await Assert.That(membersException!.Error).IsEqualTo(new DocumentClosedError());
            await Assert.That(await _client.ReadAsync(wall.ObjectId, ["Name"], cancellationToken)).Count().IsEqualTo(1);
        }
    }

    [Test]
    public async Task Read_ApplicationObjectAfterItsDocumentClosed_HasTheActiveDocument(CancellationToken cancellationToken)
    {
        // Arrange
        var nextDocument = _client.Model.OpenDocument("d:2");
        _client.Model.PathStarts["Ribbon"] = new SampleRibbon();
        var ribbon = await _client.OpenAsync("Ribbon", cancellationToken);
        var firstDocumentName = await ReadDocumentNameAsync(ribbon, cancellationToken);

        // Act
        _client.Model.CloseDocument(_client.Document);
        var members = await _client.ReadAsync(ribbon.ObjectId, ["Tabs"], cancellationToken);
        var nextDocumentName = await ReadDocumentNameAsync(ribbon, cancellationToken);
        _client.Model.CloseDocument(nextDocument);
        var lastDocumentName = await ReadDocumentNameAsync(ribbon, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstDocumentName).IsEqualTo("d:1");
            await Assert.That(members.Select(static member => (member.Name, member.State))).IsEquivalentTo([("Tabs", MemberState.Evaluated)]);
            await Assert.That(nextDocumentName).IsEqualTo("d:2");
            await Assert.That(lastDocumentName).IsEqualTo("No document");
        }
    }

    [Test]
    public async Task Read_MemberOfApplicationObjectAfterItsDocumentClosed_FailsWithDocumentClosed(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Model.PathStarts["Ribbon"] = new SampleRibbon();
        var tabs = await _client.OpenAsync("Ribbon.Tabs", cancellationToken);

        // Act
        _client.Model.CloseDocument(_client.Document);

        // Assert
        var exception = await Assert.That(async () => await _client.ReadAsync(tabs.ObjectId, null, cancellationToken)).Throws<ContractException>();
        await Assert.That(exception!.Error).IsEqualTo(new DocumentClosedError());
    }

    [Test]
    public async Task Release_OpenObject_InvalidatesItsIdentifier(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42 });
        var description = await _client.OpenAsync("42", cancellationToken);

        // Act
        await _client.Inspection.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [description.ObjectId] }, cancellationToken);

        // Assert
        var exception = await Assert.That(async () => await _client.ReadAsync(description.ObjectId, null, cancellationToken)).Throws<ContractException>();

        using (Assert.Multiple())
        {
            await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = description.ObjectId });
            await Assert.That(_client.Objects.Registry.Count).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Release_OneOfTwoIdentifiers_PreservesOther(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWall { Id = 42, Name = "Partition" });
        var releasedWall = await _client.OpenAsync("42", cancellationToken);
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        await _client.Inspection.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [releasedWall.ObjectId] }, cancellationToken);
        var members = await _client.ReadAsync(wall.ObjectId, ["Name"], cancellationToken);

        // Assert
        await Assert.That(members.Single().Value).IsEqualTo(new TextValue { Text = "Partition" });
    }

    [Test]
    [Arguments(ReleaseCause.Request)]
    [Arguments(ReleaseCause.ClosedDocument)]
    [Arguments(ReleaseCause.ClosedConnection)]
    public async Task Release_ReadObjects_CollectsThem(ReleaseCause cause, CancellationToken cancellationToken)
    {
        // Arrange
        var link = _client.Model.OpenDocument("d:2");
        var references = await OpenLayersAsync(link, cancellationToken);

        // Act
        switch (cause)
        {
            case ReleaseCause.Request:
                await _client.Inspection.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [..references.Select(static reference => reference.ObjectId)] }, cancellationToken);
                break;
            case ReleaseCause.ClosedDocument:
                _client.Model.CloseDocument(link);
                break;
            case ReleaseCause.ClosedConnection:
                _client.Inspection.Dispose();
                break;
        }

        // Assert
        // The thread that opened the layers can still return from its methods, and their stack references the layers
        await Assert.That(() => CountReferencedLayers(references)).WaitsFor(static count => count.IsEqualTo(0), TimeSpan.FromSeconds(30));
    }

    [Test]
    public async Task Dispose_Inspection_IsCollectedWhileRevitRuns()
    {
        // Act
        var reference = OpenAndDispose();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Assert
        await Assert.That(reference.IsAlive).IsFalse();
        return;

        [MethodImpl(MethodImplOptions.NoInlining)]
        WeakReference OpenAndDispose()
        {
            using var inspection = new RevitLookup.Backend.Inspection.RevitInspection<SampleDocument>(new RevitLookup.Backend.Inspection.Objects.OpenObjects<SampleDocument>(new RevitLookup.Backend.Threading.RevitQueue(_client.RevitThread, _client.TimeProvider), _client.Model), _client.TimeProvider);

            return new WeakReference(inspection);
        }
    }

    private async Task<string> ReadDocumentNameAsync(InspectedObject inspectedObject, CancellationToken cancellationToken)
    {
        var result = await _client.SendAsync(inspection => inspection.ConvertAsync(new ConvertNumberRequest { ObjectId = inspectedObject.ObjectId, Value = 1 }, cancellationToken));

        return result.Angle.Text;
    }

    private static int CountReferencedLayers(IReadOnlyList<(string ObjectId, WeakReference Layer)> references)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        return references.Count(static reference => reference.Layer.IsAlive);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private async Task<List<(string ObjectId, WeakReference Layer)>> OpenLayersAsync(SampleDocument document, CancellationToken cancellationToken)
    {
        var wallType = document.Add(new SampleWallType { Id = 7, Layers = { new SampleLayer("Brick", 0.4), new SampleLayer("Air", 0.2) } });
        var first = await _client.OpenAsync("7.Layers[0]", cancellationToken, document.Id);
        var second = await _client.OpenAsync("7.Layers[1]", cancellationToken, document.Id);
        List<(string, WeakReference)> references = [(first.ObjectId, new WeakReference(wallType.Layers[0])), (second.ObjectId, new WeakReference(wallType.Layers[1]))];
        wallType.Layers.Clear();

        return references;
    }

    internal enum ReleaseCause
    {
        Request,
        ClosedDocument,
        ClosedConnection
    }
}

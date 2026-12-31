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

using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Tests.Inspection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Selection;

internal sealed class RevitSelectionTests : IDisposable
{
    private readonly InspectionClient _client = new();
    private readonly RevitSelection<SampleDocument> _selection;
    private readonly FakeRevitSelection _window = new();

    public RevitSelectionTests()
    {
        _selection = ActivatorUtilities.CreateInstance<RevitSelection<SampleDocument>>(_client.Services, _window);
    }

    [Before(Test)]
    public void AddElements()
    {
        SampleBuilding.AddTo(_client.Document);
    }

    [After(Test)]
    public void Dispose()
    {
        _selection.Dispose();
        _client.Dispose();
    }

    [Test]
    public async Task Select_ObjectsOfTwoDocuments_SelectsThemInTheirWindows(CancellationToken cancellationToken)
    {
        // Arrange
        var secondDocument = _client.Model.OpenDocument("d:2");
        secondDocument.Add(new SampleElement { Id = 1, Name = "Grid A" });
        var objectIds = new List<string> { await OpenAsync("201", "d:1", cancellationToken), await OpenAsync("1", "d:2", cancellationToken), await OpenAsync("301", "d:1", cancellationToken) };

        // Act
        await RunAsync(_selection.SelectAsync(new SelectObjectsRequest { ObjectIds = objectIds }, cancellationToken));

        // Assert
        await Assert.That(_window.Selections).IsEquivalentTo([("d:1", "201,301", false), ("d:2", "1", false)], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Select_NoObjects_ClearsSelectionOfActiveDocument(CancellationToken cancellationToken)
    {
        // Act
        await RunAsync(_selection.SelectAsync(new SelectObjectsRequest { ObjectIds = [] }, cancellationToken));

        // Assert
        await Assert.That(_window.Selections).IsEquivalentTo([("d:1", string.Empty, false)]);
    }

    [Test]
    public async Task Select_ObjectWithoutReference_DoesNotChangeSelection(CancellationToken cancellationToken)
    {
        // Arrange
        var wallId = await OpenAsync("201", "d:1", cancellationToken);
        var documentId = await OpenAsync("Document", "d:1", cancellationToken);

        // Act
        var response = RunAsync(_selection.SelectAsync(new SelectObjectsRequest { ObjectIds = [wallId, documentId] }, cancellationToken));

        // Assert
        var exception = await Assert.That(async () => await response).Throws<ContractException>();

        using (Assert.Multiple())
        {
            await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = documentId });
            await Assert.That(_window.Selections).IsEmpty();
        }
    }

    [Test]
    public async Task Show_Element_SelectsItInView(CancellationToken cancellationToken)
    {
        // Arrange
        var wallId = await OpenAsync("201", "d:1", cancellationToken);

        // Act
        await RunAsync(_selection.ShowAsync(new ShowObjectsRequest { ObjectIds = [wallId] }, cancellationToken));

        // Assert
        await Assert.That(_window.Selections).IsEquivalentTo([("d:1", "201", true)]);
    }

    [Test]
    public async Task Show_ElementType_ThrowsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        var typeId = await OpenAsync("101", "d:1", cancellationToken);

        // Act
        var response = RunAsync(_selection.ShowAsync(new ShowObjectsRequest { ObjectIds = [typeId] }, cancellationToken));

        // Assert
        var exception = await Assert.That(async () => await response).Throws<ContractException>();
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = typeId });
    }

    [Test]
    public async Task Changed_SelectionOfPerson_ContainsOpenObjects(CancellationToken cancellationToken)
    {
        // Arrange
        var state = WaitForChangeAsync();

        // Act
        _window.Change(_client.Document, 201, 999, 301);
        _client.RevitThread.RunAll();
        var objectIds = (await state.WaitAsync(cancellationToken)).ObjectIds;
        var description = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = objectIds }, cancellationToken));

        // Assert
        await Assert.That(description.Objects.Select(static selectedObject => selectedObject.Path)).IsEquivalentTo(["201", "301"], CollectionOrdering.Matching).Because("the document doesn't contain the element 999");
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Changed_RequestOfClient_ContainsPathOfRequest(bool isShown, CancellationToken cancellationToken)
    {
        // Arrange
        const string path = "101.Layers[0]";
        ((SampleWallType)_client.Document.Elements[101]).Layers.Add(new SampleLayer("Brick", width: 0.4));
        var layerId = await OpenAsync(path, "d:1", cancellationToken);
        var state = WaitForChangeAsync();

        // Act
        await RunAsync(isShown ? _selection.ShowAsync(new ShowObjectsRequest { ObjectIds = [layerId] }, cancellationToken) : _selection.SelectAsync(new SelectObjectsRequest { ObjectIds = [layerId] }, cancellationToken));
        _client.RevitThread.RunAll();
        var sentPaths = await DescribePathsAsync((await state.WaitAsync(cancellationToken)).ObjectIds, cancellationToken);
        var nextState = WaitForChangeAsync();
        _window.Change(_client.Document, 202);
        _client.RevitThread.RunAll();
        var nextPaths = await DescribePathsAsync((await nextState.WaitAsync(cancellationToken)).ObjectIds, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(sentPaths).IsEquivalentTo([path]).Because("the client recognizes its own selection by the path");
            await Assert.That(nextPaths).IsEquivalentTo(["202"]);
        }
    }

    [Test]
    public async Task Changed_WaitingRequest_ReadsSelectionBeforeIt(CancellationToken cancellationToken)
    {
        // Arrange
        var openCount = 0;
        var waitingRequest = _client.Objects.RunAsync(_ => CountOpenObjects(), cancellationToken);

        // Act
        _window.Change(_client.Document, 201, 301);
        _client.RevitThread.RunAll();
        await waitingRequest;

        // Assert
        await Assert.That(openCount).IsEqualTo(2);
        return;

        IEnumerable<string?> CountOpenObjects()
        {
            openCount = _client.Objects.Registry.Count;
            yield return "Completed";
        }
    }

    [Test]
    public async Task Changed_TwoSelectionsBeforeRead_RaisesOnlyLast(CancellationToken cancellationToken)
    {
        // Arrange
        var states = new List<SelectionState>();
        _selection.Changed += (_, selectionState) => states.Add(selectionState);
        var state = WaitForChangeAsync();

        // Act
        _window.Change(_client.Document, 201, 202, 203);
        _window.Change(_client.Document, 301);
        _client.RevitThread.RunAll();
        await state.WaitAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(states).Count().IsEqualTo(1);
            await Assert.That(states[0].ObjectIds).Count().IsEqualTo(1);
            await Assert.That(_client.Objects.Registry.Count).IsEqualTo(1).Because("the canceled read released its objects");
        }
    }

    [Test]
    public async Task Changed_SelectionsOfTwoDocumentsBeforeRead_RaisesOneForEachDocument(CancellationToken cancellationToken)
    {
        // Arrange
        var secondDocument = _client.Model.OpenDocument("d:2");
        secondDocument.Add(new SampleElement { Id = 1, Name = "Grid A" });
        var changes = WaitForChangesAsync(count: 2);

        // Act
        _window.Change(_client.Document, 201);
        _window.Change(secondDocument, 1);
        _client.RevitThread.RunAll();

        // Assert
        await Assert.That(await DescribeChangesAsync(await changes.WaitAsync(cancellationToken), cancellationToken)).IsEquivalentTo([("d:1", "201"), ("d:2", "1")]);
    }

    [Test]
    public async Task Changed_RequestWithObjectsOfTwoDocuments_ContainsObjectsOfItsDocument(CancellationToken cancellationToken)
    {
        // Arrange
        var secondDocument = _client.Model.OpenDocument("d:2");
        secondDocument.Add(new SampleElement { Id = 1, Name = "Grid A" });
        var objectIds = new List<string> { await OpenAsync("201", "d:1", cancellationToken), await OpenAsync("1", "d:2", cancellationToken) };
        var changes = WaitForChangesAsync(count: 2);

        // Act
        await RunAsync(_selection.SelectAsync(new SelectObjectsRequest { ObjectIds = objectIds }, cancellationToken));
        _client.RevitThread.RunAll();

        // Assert
        await Assert.That(await DescribeChangesAsync(await changes.WaitAsync(cancellationToken), cancellationToken)).IsEquivalentTo([("d:1", "201"), ("d:2", "1")]);
    }

    [Test]
    public async Task Dispose_WaitingChange_OpensNoObject()
    {
        // Arrange
        _window.Change(_client.Document, 201, 301);

        // Act
        _selection.Dispose();
        _client.RevitThread.RunAll();

        // Assert
        await Assert.That(_client.Objects.Registry.Count).IsEqualTo(0);
    }

    [Test]
    public async Task Pick_Object_OpensIt(CancellationToken cancellationToken)
    {
        // Arrange
        var layer = new SampleLayer("Brick", width: 0.4);

        // Act
        var response = _selection.PickAsync(new PickObjectRequest { PickKind = PickKind.Face }, cancellationToken);
        _window.Pick.SetResult(new InspectedSource<SampleDocument>(layer, _client.Document, "201.GetGeometryObjectFromReference()"));
        await _client.RevitThread.WaitForPostAsync(cancellationToken);
        var result = await _client.CompleteAsync(response);
        var description = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [result.ObjectId!] }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_window.PickKind).IsEqualTo(PickKind.Face);
            await Assert.That(description.Objects[0].Path).IsEqualTo("201.GetGeometryObjectFromReference()");
        }
    }

    [Test]
    public async Task Pick_CanceledByPerson_ReturnsNoObject(CancellationToken cancellationToken)
    {
        // Act
        var response = _selection.PickAsync(new PickObjectRequest { PickKind = PickKind.Edge }, cancellationToken);
        _window.Pick.SetResult(null);

        // Assert
        await Assert.That((await response).ObjectId).IsNull();
    }

    [Test]
    public async Task Pick_CanceledByClient_ThrowsOperationCanceled(CancellationToken cancellationToken)
    {
        // Arrange
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act
        var response = _selection.PickAsync(new PickObjectRequest { PickKind = PickKind.Point }, cancellation.Token);
        await cancellation.CancelAsync();

        // Assert
        await Assert.That(async () => await response).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task Pick_UnknownKind_ThrowsNotFound(CancellationToken cancellationToken)
    {
        // Act
        var response = _selection.PickAsync(new PickObjectRequest { PickKind = PickKind.UnknownFutureValue }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(async () => await response).Throws<ContractException>();
            await Assert.That(_window.PickKind).IsNull();
        }
    }

    private async Task<string> OpenAsync(string path, string documentId, CancellationToken cancellationToken)
    {
        var description = await _client.OpenAsync(path, cancellationToken, documentId);

        return description.ObjectId;
    }

    private async Task<IReadOnlyList<string>> DescribePathsAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        var description = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = objectIds }, cancellationToken));

        return [..description.Objects.Select(static selectedObject => selectedObject.Path)];
    }

    private async Task<IReadOnlyList<(string DocumentId, string Path)>> DescribeChangesAsync(IReadOnlyList<SelectionState> changes, CancellationToken cancellationToken)
    {
        var descriptions = new List<(string DocumentId, string Path)>();

        foreach (var change in changes)
        {
            descriptions.AddRange((await DescribePathsAsync(change.ObjectIds, cancellationToken)).Select(path => (change.DocumentId, path)));
        }

        return descriptions;
    }

    private async Task RunAsync(Task response)
    {
        _client.RevitThread.RunAll();
        await response;
    }

    private Task<SelectionState> WaitForChangeAsync()
    {
        var completion = new TaskCompletionSource<SelectionState>(TaskCreationOptions.RunContinuationsAsynchronously);
        _selection.Changed += (_, state) => completion.TrySetResult(state);

        return completion.Task;
    }

    private Task<IReadOnlyList<SelectionState>> WaitForChangesAsync(int count)
    {
        var completion = new TaskCompletionSource<IReadOnlyList<SelectionState>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var changes = new ConcurrentQueue<SelectionState>();
        _selection.Changed += (_, state) =>
        {
            changes.Enqueue(state);

            if (changes.Count == count)
            {
                completion.TrySetResult([..changes]);
            }
        };

        return completion.Task;
    }
}

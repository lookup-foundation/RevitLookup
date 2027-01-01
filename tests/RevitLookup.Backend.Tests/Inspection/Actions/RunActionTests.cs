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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Actions;

internal sealed class RunActionTests : IDisposable
{
    private readonly InspectionClient _client = new();

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task RunAction_CommandWithResults_OpensThemInTheDocumentOfTheObject(CancellationToken cancellationToken)
    {
        // Arrange
        var layer = new SampleLayer("Brick", 0.35);
        var length = new SampleLength(10);
        _client.Actions.Results = [layer, length];
        var request = new RunActionRequest { ObjectId = Open(new SampleRule(isEnabled: true)), ActionId = "checkModel" };

        // Act
        var result = await _client.SendAsync(inspection => inspection.RunActionAsync(request, cancellationToken));
        var sources = result.ObjectIds.Select(_client.Objects.Registry.Resolve).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(sources.Select(static source => source.Value)).IsEquivalentTo(new object[] { layer, length }, CollectionOrdering.Matching);
            await Assert.That(sources).All(source => source.Document == _client.Document && source.Path == "Rule");
        }
    }

    [Test]
    public async Task RunAction_Command_CompletesTheRequestInTheSameTimeSlice(CancellationToken cancellationToken)
    {
        // Arrange
        var request = new RunActionRequest { ObjectId = Open(new SampleCommand("Door")), ActionId = "runInRevit" };
        var response = _client.Inspection.RunActionAsync(request, cancellationToken);

        // Act
        while (_client.Actions.Runs.Count == 0 && _client.RevitThread.RunIdle())
        {
        }

        // Assert
        await Assert.That(_client.Actions.Runs).Count().IsEqualTo(1);
        await Assert.That(_client.RevitThread.HasPostedAction).IsFalse().Because("a command of Revit that starts between two time slices repeats the request");
        await response;
    }

    [Test]
    public async Task RunAction_DeletedElement_ThrowsItsIdentifier(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = _client.Document.Add(new SampleWall { Id = 875211, Name = "Exterior - Brick" });
        var objectId = _client.Objects.Registry.Add(_client.Objects.CreateSource(wall, _client.Document));
        _client.Document.Elements.Clear();

        // Act
        var exception = await Assert.That(() => _client.SendAsync(inspection => inspection.RunActionAsync(new RunActionRequest { ObjectId = objectId, ActionId = "delete" }, cancellationToken))).Throws<ContractException>();

        // Assert
        await Assert.That((exception!.Error as ObjectDeletedError)?.ObjectIds).IsEquivalentTo([objectId]);
    }

    private string Open(object value)
    {
        return _client.Objects.Registry.Add(new InspectedSource<SampleDocument>(value, _client.Document, "Rule"));
    }
}

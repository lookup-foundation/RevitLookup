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
using RevitLookup.Backend.Inspection.Actions;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Actions;

internal sealed class ObjectActionsTests : IDisposable
{
    private readonly ObjectActions<SampleDocument> _actions;
    private readonly InspectionClient _client = new();
    private readonly SampleWall _wall;

    public ObjectActionsTests()
    {
        _actions = _client.Services.GetRequiredService<ObjectActions<SampleDocument>>();
        _wall = _client.Document.Add(new SampleWall { Id = 42, Name = "Exterior - Brick" });
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task GetActions_Element_ReturnsSelectionAndThenDeletion()
    {
        // Act
        var actions = _actions.GetActions(CreateSource(_wall));

        // Assert
        await Assert.That(actions).IsEquivalentTo(
        [
            new ObjectAction { Id = "select", Name = "Select in Revit", Shortcut = "F6", CanExecute = true, ChangesModel = false },
            new ObjectAction { Id = "show", Name = "Zoom to Selection", Shortcut = "F7", CanExecute = true, ChangesModel = false },
            new ObjectAction { Id = "delete", Name = "Delete", Shortcut = "Delete", CanExecute = true, ChangesModel = true }
        ], CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetActions_Type_CanNotBeShown()
    {
        // Arrange
        var wallType = _client.Document.Add(new SampleWallType { Id = 7 });

        // Act
        var enabledActions = GetEnabledActions(CreateSource(wallType));

        // Assert
        await Assert.That(enabledActions).IsEquivalentTo(["select", "delete"]);
    }

    [Test]
    public async Task GetActions_LinkedElement_ReturnsDisabledCommands()
    {
        // Arrange
        var link = _client.Model.OpenLink(_client.Document, 731204, "d:2");
        var linkedWall = CreateSource(link.Add(new SampleWall { Id = 42 }));

        // Act
        var actions = _actions.GetActions(linkedWall);

        // Assert
        await Assert.That(actions).Count().IsEqualTo(3);
        await Assert.That(GetEnabledActions(linkedWall)).IsEmpty();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task GetActions_Geometry_IsEnabledOnlyWithReference(bool hasReference)
    {
        // Arrange
        var layer = new InspectedSource<SampleDocument>(new SampleLayer("Brick", 0.35) { IsValid = hasReference }, _client.Document, "7.Layers[0]");

        // Act
        var actions = _actions.GetActions(layer);

        // Assert
        await Assert.That(actions.Select(static action => (action.Id, action.CanExecute))).IsEquivalentTo([("select", hasReference), ("show", hasReference)]);
    }

    [Test]
    public async Task GetActions_ObjectsOfRevit_ReturnTheirCommand()
    {
        // Act
        var command = _actions.GetActions(CreateSource(new SampleCommand("Door")));
        var disabledRule = _actions.GetActions(CreateSource(new SampleRule(isEnabled: false)));
        var length = _actions.GetActions(CreateSource(new SampleLength(10)));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(command).IsEquivalentTo([new ObjectAction { Id = "runInRevit", Name = "Run in Revit", CanExecute = true, ChangesModel = false }]);
            await Assert.That(disabledRule).IsEquivalentTo([new ObjectAction { Id = "checkModel", Name = "Check the Model", CanExecute = false, ChangesModel = false }]);
            await Assert.That(length).IsEmpty();
        }
    }

    [Test]
    [Arguments("select", false)]
    [Arguments("show", true)]
    public async Task Run_Selection_SelectsElement(string actionId, bool isShown)
    {
        // Act
        _actions.Run(actionId, CreateSource(_wall));

        // Assert
        await Assert.That(_client.Selection.Selections).IsEquivalentTo([("d:1", "42", isShown)]);
    }

    [Test]
    public async Task Run_Deletion_RunsOneNamedTransaction()
    {
        // Act
        _actions.Run("delete", CreateSource(_wall));

        // Assert
        await Assert.That(_client.Document.Elements).IsEmpty();
        await Assert.That(_client.Model.TransactionNames).IsEquivalentTo(["Delete Exterior - Brick"]);
    }

    [Test]
    public async Task Run_RejectedDeletion_ThrowsMessagesOfRevit()
    {
        // Arrange
        _client.Model.RejectionMessages = ["The wall can't be deleted."];

        // Act
        var exception = await Assert.That(() => _actions.Run("delete", CreateSource(_wall))).Throws<ContractException>();

        // Assert
        await Assert.That((exception!.Error as RevitRejectedError)?.Messages).IsEquivalentTo(["The wall can't be deleted."]);
        await Assert.That(_client.Document.Elements).ContainsKey(_wall.Id);
    }

    [Test]
    [Arguments("checkModel")]
    [Arguments("explode")]
    public async Task Run_UnavailableCommand_ThrowsItsIdentifier(string actionId)
    {
        // Arrange
        var disabledRule = CreateSource(new SampleRule(isEnabled: false));

        // Act
        var exception = await Assert.That(() => _actions.Run(actionId, disabledRule)).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = actionId });
        await Assert.That(_client.Actions.Runs).IsEmpty();
    }

    private InspectedSource<SampleDocument> CreateSource(object value)
    {
        return new InspectedSource<SampleDocument>(value, (value as SampleElement)?.Document ?? _client.Document, "Object");
    }

    private string[] GetEnabledActions(InspectedSource<SampleDocument> source)
    {
        return [.._actions.GetActions(source).Where(static action => action.CanExecute).Select(static action => action.Id)];
    }
}

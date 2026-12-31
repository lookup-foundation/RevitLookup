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

using Autodesk.Revit.UI;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tools;
using RevitLookup.Inspection.Objects;

namespace RevitLookup.Descriptors.Tests.Tools;

internal sealed class RevitToolsTests : ContractsTest
{
    [Test]
    public async Task RunAction_SelectWall_SelectsItInRevit(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await OpenAsync($"{Wall.Id.ToInt64()}", cancellationToken);

        // Act
        var result = await Task.Run(() => Tools.RunActionAsync(new RunActionRequest { ObjectId = wall.ObjectId, ActionId = "select" }, cancellationToken), cancellationToken);

        // Assert
        await Assert.That(new UIDocument(Document).Selection.GetElementIds()).IsEquivalentTo([Wall.Id]);
        await Assert.That(result.ObjectIds).IsEmpty();
    }

    [Test]
    public async Task RunAction_DeleteWall_DeletesItFromDocument(CancellationToken cancellationToken)
    {
        // Arrange
        var wallId = Wall.Id;
        var wall = await OpenAsync($"{wallId.ToInt64()}", cancellationToken);

        // Act
        await Task.Run(() => Tools.RunActionAsync(new RunActionRequest { ObjectId = wall.ObjectId, ActionId = "delete" }, cancellationToken), cancellationToken);

        // Assert
        await Assert.That(Document.GetElement(wallId)).IsNull();
    }

    [Test]
    public async Task Open_Element_ContainsCommandsThatRevitPermits(CancellationToken cancellationToken)
    {
        // Act
        var wall = await OpenAsync($"{Wall.Id.ToInt64()}", cancellationToken);
        var wallType = await OpenAsync($"{Wall.WallType.Id.ToInt64()}", cancellationToken);
        var projectInformation = await OpenAsync($"{Document.ProjectInformation.Id.ToInt64()}", cancellationToken);
        var command = await OpenAsync("Commands[\"ArchitecturalWall\"]", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetEnabledActions(wall)).IsEquivalentTo(["select", "show", "delete"]);
            await Assert.That(GetEnabledActions(wallType)).DoesNotContain("show").Because("a view doesn't contain the type of a wall");
            await Assert.That(GetEnabledActions(projectInformation)).DoesNotContain("delete").Because("Revit doesn't delete the information about the project");
            await Assert.That(GetEnabledActions(command)).IsEquivalentTo(["runInRevit"]);
        }
    }

    private static string[] GetEnabledActions(InspectedObject inspectedObject)
    {
        return [..inspectedObject.Actions.Where(static action => action.CanExecute).Select(static action => action.Id)];
    }
}

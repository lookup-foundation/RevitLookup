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
using Nice3point.TUnit.Revit;
using RevitLookup.Inspection;

namespace RevitLookup.Descriptors.Tests.Interface;

internal sealed class AddinActionsTests : RevitApiUiTest
{
    private readonly string _documentPath = Path.Combine(Path.GetTempPath(), $"RevitLookup.Descriptors.Tests.{Guid.NewGuid()}.rvt");

    [Before(Test)]
    public void SaveDocument()
    {
        var document = UiApplication.Application.NewProjectDocument(UnitSystem.Metric);
        using (var transaction = new Transaction(document, "Prepare the model"))
        {
            transaction.Start();
            var level = Level.Create(document, elevation: 0);
            Wall.Create(document, Line.CreateBound(XYZ.Zero, new XYZ(10, 0, 0)), level.Id, structural: false);
            transaction.Commit();
        }

        document.SaveAs(_documentPath);
        document.Close(saveModified: false);
    }

    [Test]
    public async Task GetActions_Wall_ReturnsEveryReleasedCommand()
    {
        // Arrange
        var document = UiApplication.OpenAndActivateDocument(_documentPath).Document;
        var wall = FindWall(document);

        // Act
        var actions = AddinActions.Default.GetActions(wall).Select(action => action.ToContract(wall, document)).ToArray();
        var typeActions = AddinActions.Default.GetActions(wall.WallType).Select(action => action.ToContract(wall.WallType, document)).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(string.Join(" ", actions.Select(static action => action.Id))).IsEqualTo("select show delete");
            await Assert.That(actions).All(static action => action.CanExecute);
            await Assert.That(actions.Single(static action => action.ChangesModel).Id).IsEqualTo("delete");
            await Assert.That(typeActions.Single(static action => action.Id == "show").CanExecute).IsFalse().Because("a view doesn't contain the type of a wall");
        }
    }

    [Test]
    public async Task Execute_SelectWall_SelectsWallInDocument()
    {
        // Arrange
        var uiDocument = UiApplication.OpenAndActivateDocument(_documentPath);
        var wall = FindWall(uiDocument.Document);
        var action = AddinActions.Default.GetActions(wall).Single(static action => action.Id == "select");

        // Act
        action.Execute(wall, uiDocument.Document);

        // Assert
        await Assert.That(uiDocument.Selection.GetElementIds()).IsEquivalentTo([wall.Id]);
    }

    [Test]
    public async Task GetActions_RevitCommand_RunsInRevit()
    {
        // Arrange
        var document = UiApplication.OpenAndActivateDocument(_documentPath).Document;
        var commandId = RevitCommandId.LookupPostableCommandId(PostableCommand.ArchitecturalWall);

        // Act
        var action = AddinActions.Default.GetActions(commandId).Single().ToContract(commandId, document);
        var descriptor = AddinDescriptors.Default.GetDescriptor(commandId)!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(action.Id).IsEqualTo("runInRevit");
            await Assert.That(action.CanExecute).IsTrue();
            await Assert.That(descriptor.Name).IsEqualTo("Architectural Wall");
            await Assert.That(((IDescriptorAnnotator)descriptor).RowText).IsEqualTo("WA").Because("Revit assigns these keys to the command by default");
        }
    }

    private static Wall FindWall(Document document)
    {
        return new FilteredElementCollector(document).OfClass(typeof(Wall)).Cast<Wall>().Single();
    }
}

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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tools;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Selection;

internal sealed class EmulatedSelectionTests
{
    private const string Wall = "875211";

    [Test]
    public async Task Select_Element_RaisesChanged(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var changedState = new TaskCompletionSource<SelectionState>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Client.Selection.Changed += (_, state) => changedState.TrySetResult(state);

        // Act
        await connection.Client.Selection.SelectAsync(new SelectObjectsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken);
        var state = await changedState.Task.WaitAsync(cancellationToken);
        var selection = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = state.ObjectIds }, cancellationToken);

        // Assert
        await Assert.That(selection.Objects.Single().Element).IsEqualTo(wall.Element);
        await Assert.That(connection.Addin.Selection.SelectedElements.Single().Id).IsEqualTo(875211);
    }

    [Test]
    public async Task Select_Face_RequiresRevit2023(CancellationToken cancellationToken)
    {
        // Arrange
        using var previousConnection = await EmulatedConnection.OpenAsync(cancellationToken, 2022);
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, 2023);
        const string facePath = $"{Wall}.Geometry[0][0].Faces[0]";
        var previousFace = await previousConnection.OpenAsync(facePath, cancellationToken);
        var face = await connection.OpenAsync(facePath, cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => previousConnection.Client.Selection.SelectAsync(new SelectObjectsRequest { ObjectIds = [previousFace.ObjectId] }, cancellationToken));
        await connection.Client.Selection.SelectAsync(new SelectObjectsRequest { ObjectIds = [face.ObjectId] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = previousFace.ObjectId });
            await Assert.That(previousFace.Actions).IsEmpty();
            await Assert.That(face.Actions.Select(static action => $"{action.Name} ({action.Shortcut})")).IsEquivalentTo(["Select in Revit (F6)", "Zoom to Selection (F7)"], CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("select")]
    [Arguments("show")]
    public async Task RunAction_Face_SelectsIt(string actionId, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var face = await connection.OpenAsync($"{Wall}.Geometry[0][0].Faces[0]", cancellationToken);
        var changedState = new TaskCompletionSource<SelectionState>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Client.Selection.Changed += (_, state) => changedState.TrySetResult(state);

        // Act
        await connection.Client.Tools.RunActionAsync(new RunActionRequest { ObjectId = face.ObjectId, ActionId = actionId }, cancellationToken);
        var state = await changedState.Task.WaitAsync(cancellationToken);
        var selection = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = state.ObjectIds }, cancellationToken);

        // Assert
        await Assert.That(selection.Objects.Single().Path).IsEqualTo($"{Wall}.GetGeometryObjectFromReference()");
    }

    [Test]
    public async Task Delete_SelectedElement_LeavesSelectionEmpty(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = connection.Addin.Revit.Session.ActiveDocument!;
        connection.Addin.Selection.Select([document.FindElement(875211)!]);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        await connection.Client.Editing.DeleteAsync(new() { ObjectIds = [wall.ObjectId] }, cancellationToken);

        // Assert
        await Assert.That(connection.Addin.Selection.SelectedElements).IsEmpty();
    }

    [Test]
    [Arguments(PickKind.Face, "Autodesk.Revit.DB.PlanarFace")]
    [Arguments(PickKind.Edge, "Autodesk.Revit.DB.Edge")]
    [Arguments(PickKind.Point, "Autodesk.Revit.DB.XYZ")]
    [Arguments(PickKind.SubElement, "Autodesk.Revit.DB.Subelement")]
    [Arguments(PickKind.LinkedElement, "Autodesk.Revit.DB.Wall")]
    public async Task Pick_DeveloperPicks_ReturnsObjectOfKind(PickKind pickKind, string expectedType, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var selection = connection.Addin.Selection;
        var pickStarted = WaitForPick(connection);

        // Act
        var pick = connection.Client.Selection.PickAsync(new PickObjectRequest { PickKind = pickKind }, cancellationToken);
        await pickStarted.WaitAsync(cancellationToken);
        var waitReason = connection.Addin.Revit.WaitReason;
        selection.CompletePick(isCanceled: false);
        var result = await pick;
        var pickedObjects = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [result.ObjectId!] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(waitReason).IsEqualTo(WaitReason.CommandActive);
            await Assert.That(pickedObjects.Objects.Single().Type).IsEqualTo(expectedType);
            await Assert.That(connection.Addin.Revit.WaitReason).IsNull();
            await Assert.That(selection.ActivePickKind).IsNull();
        }
    }

    [Test]
    public async Task Pick_DeveloperCancels_ReturnsNoObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var pickStarted = WaitForPick(connection);

        // Act
        var pick = connection.Client.Selection.PickAsync(new PickObjectRequest { PickKind = PickKind.Face }, cancellationToken);
        await pickStarted.WaitAsync(cancellationToken);
        connection.Addin.Selection.CompletePick(isCanceled: true);

        // Assert
        await Assert.That((await pick).ObjectId).IsNull();
    }

    [Test]
    public async Task Pick_ClientCancels_EndsCommand(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var pickStarted = WaitForPick(connection);

        // Act
        var pick = connection.Client.Selection.PickAsync(new PickObjectRequest { PickKind = PickKind.Face }, cancellation.Token);
        await pickStarted.WaitAsync(cancellationToken);
        await cancellation.CancelAsync();

        // Assert
        await Assert.That(async () => await pick).Throws<OperationCanceledException>();
        await connection.Addin.Revit.Ready.WaitAsync(cancellationToken);
    }

    private static Task WaitForPick(EmulatedConnection connection)
    {
        var pickStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Addin.Selection.PickChanged += (_, _) => pickStarted.TrySetResult();

        return pickStarted.Task;
    }
}

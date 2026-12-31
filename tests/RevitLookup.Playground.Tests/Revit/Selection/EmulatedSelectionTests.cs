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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tools;

namespace RevitLookup.Playground.Tests.Revit.Selection;

internal sealed class EmulatedSelectionTests
{
    private const string Wall = "875211";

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

    private static Task WaitForPick(EmulatedConnection connection)
    {
        var pickStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.Addin.Selection.PickChanged += (_, _) => pickStarted.TrySetResult();

        return pickStarted.Task;
    }
}

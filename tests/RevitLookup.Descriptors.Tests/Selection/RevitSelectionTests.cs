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
using RevitLookup.Contracts.Selection;
using RevitLookup.Inspection.Objects;

namespace RevitLookup.Descriptors.Tests.Selection;

internal sealed class RevitSelectionTests : ContractsTest
{
    [Test]
    public async Task Select_Wall_SelectsItAndRaisesChanged(CancellationToken cancellationToken)
    {
        // Arrange
        var completion = new TaskCompletionSource<SelectionState>(TaskCreationOptions.RunContinuationsAsynchronously);
        Selection.Changed += (_, state) => completion.TrySetResult(state);
        var wall = await OpenAsync($"{Wall.Id.ToInt64()}", cancellationToken);

        // Act
        await Task.Run(() => Selection.SelectAsync(new SelectObjectsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken), cancellationToken);
        var selection = await completion.Task.WaitAsync(cancellationToken);
        var description = await Task.Run(() => Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = selection.ObjectIds }, cancellationToken), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(new UIDocument(Document).Selection.GetElementIds()).IsEquivalentTo([Wall.Id]);
            await Assert.That(description.Objects.Single().Element).IsEqualTo(wall.Element);
        }
    }

    [Test]
    public async Task GetSelection_SelectedWall_ReturnsItsReference()
    {
        // Arrange
        new UIDocument(Document).Selection.SetElementIds([Wall.Id]);

        // Act
        var selection = WindowSelection.GetSelection(Document)!;
        var source = WindowSelection.FindObject(selection.Document, selection.References.Single());

        // Assert
        await Assert.That(source!.Path).IsEqualTo($"{Wall.Id.ToInt64()}");
    }

    [Test]
    public async Task GetSelection_EmptySelection_ReturnsDocument()
    {
        // Act
        var selection = WindowSelection.GetSelection(Document)!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(selection.Document).IsEqualTo(Document);
            await Assert.That(selection.References).IsEmpty();
        }
    }

    [Test]
    public async Task Show_Wall_SelectsIt(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await OpenAsync($"{Wall.Id.ToInt64()}", cancellationToken);

        // Act
        await Task.Run(() => Selection.ShowAsync(new ShowObjectsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken), cancellationToken);

        // Assert
        await Assert.That(new UIDocument(Document).Selection.GetElementIds()).IsEquivalentTo([Wall.Id]);
    }
}

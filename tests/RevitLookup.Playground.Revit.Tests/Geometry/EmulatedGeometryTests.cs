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

using System.Threading.Channels;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Tests.Geometry;

internal sealed class EmulatedGeometryTests
{
    private static readonly ShapeStyle Style = new() { Color = "#FF8800", TransparencyPercent = 40 };

    [Test]
    public async Task Draw_SameObject_ReturnsSameShape(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync("875211", cancellationToken);
        var states = ObserveStates(connection);

        // Act
        var firstShape = await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = wall.ObjectId, Style = Style }, cancellationToken);
        var secondShape = await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = wall.ObjectId, Style = Style }, cancellationToken);
        await connection.Client.Geometry.HideAsync(new HideShapesRequest { ShapeIds = [firstShape.ShapeId] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(secondShape).IsEqualTo(firstShape);
            await Assert.That((await states.ReadAsync(cancellationToken)).Shapes).IsEquivalentTo([new DrawnShape { ShapeId = firstShape.ShapeId, ObjectId = wall.ObjectId, ShapeKind = ShapeKind.BoundingBox, DocumentId = wall.Element!.DocumentId, Path = "875211", Name = wall.Name }]);
            await Assert.That((await states.ReadAsync(cancellationToken)).Shapes).IsEmpty();
        }
    }

    [Test]
    public async Task Draw_SamePathWithAnotherIdentifier_ReturnsSameShape(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var firstWall = await connection.OpenAsync("875211", cancellationToken);
        var secondWall = await connection.OpenAsync("875211", cancellationToken);

        // Act
        var firstShape = await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = firstWall.ObjectId, Style = Style }, cancellationToken);
        var secondShape = await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = secondWall.ObjectId, Style = Style }, cancellationToken);

        // Assert
        await Assert.That(secondShape).IsEqualTo(firstShape);
    }

    [Test]
    public async Task Draw_ReleasedObjectOfVisibleShape_ChangesStyle(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync("875211", cancellationToken);
        var shape = await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = wall.ObjectId, Style = Style }, cancellationToken);
        await connection.Client.Inspection.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken);

        // Act
        var repeatedShape = await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = wall.ObjectId, Style = Style with { Color = "#00FF00" } }, cancellationToken);

        // Assert
        await Assert.That(repeatedShape).IsEqualTo(shape);
        await Assert.That(connection.Addin.Revit.Session.Shapes.Single().Looks).All(static look => look is { Red: 0, Green: 255, Blue: 0 });
    }

    [Test]
    public async Task Draw_FailedDrawing_ReportsErrorUntilNextDrawing(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync("875211", cancellationToken);
        var states = ObserveStates(connection);
        var request = new DrawShapeRequest { ObjectId = wall.ObjectId, Style = Style };
        await connection.Client.Geometry.DrawAsync(request, cancellationToken);
        var visibleState = await states.ReadAsync(cancellationToken);

        // Act
        connection.Addin.Revit.ShouldFailDrawing = true;
        var failedState = await states.ReadAsync(cancellationToken);
        connection.Addin.Revit.ShouldFailDrawing = false;
        await connection.Client.Geometry.DrawAsync(request, cancellationToken);
        var repeatedState = await states.ReadAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(visibleState.Shapes[0].ErrorMessage).IsNull();
            await Assert.That(failedState.Shapes[0].ErrorMessage).IsNotNull();
            await Assert.That(repeatedState.Shapes).IsEquivalentTo(visibleState.Shapes);
        }
    }

    [Test]
    public async Task CloseDocument_VisibleShape_IsAbsentInReopenedDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync("875211", cancellationToken);
        var states = ObserveStates(connection);
        await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = wall.ObjectId, Style = Style }, cancellationToken);
        await states.ReadAsync(cancellationToken);

        // Act
        connection.Addin.Revit.CloseDocument(connection.Addin.Revit.Session.ActiveDocument!);
        connection.Addin.Revit.OpenDocument(ModelSize.Medium);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((await states.ReadAsync(cancellationToken)).Shapes).IsEmpty();
            await Assert.That(connection.Addin.Revit.Session.Shapes).IsEmpty();
        }
    }

    [Test]
    [Arguments("350211", ShapeKind.BoundingBox, 2)]
    [Arguments("350211.BoundingBox[0]", ShapeKind.BoundingBox, 2)]
    [Arguments("875211.Geometry[0][0].Faces[0]", ShapeKind.Face, 4)]
    [Arguments("875211.Geometry[0][0].Faces[0].Triangulate()", ShapeKind.Mesh, 4)]
    [Arguments("875211.Location.Curve", ShapeKind.Curve, 2)]
    [Arguments("875211.Geometry[0][0].Edges[0]", ShapeKind.Curve, 2)]
    [Arguments("875211.Geometry[0][0].Faces[0].GetEdgesAsCurveLoops()[0]", ShapeKind.CurveLoop, 5)]
    [Arguments("875211.Location.Curve.GetEndPoint()[1]", ShapeKind.Point, 1)]
    public async Task GetPreview_Geometry_ContainsPointsAndIdentity(string path, ShapeKind expectedKind, int expectedPointCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var inspectedObject = await connection.OpenAsync(path, cancellationToken);
        var states = ObserveStates(connection);

        // Act
        var preview = await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = inspectedObject.ObjectId }, cancellationToken) as ShapePreview;
        await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = inspectedObject.ObjectId, Style = Style }, cancellationToken);
        var shape = (await states.ReadAsync(cancellationToken)).Shapes[0];

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(inspectedObject.PreviewKind).IsEqualTo(PreviewKind.Shape);
            await Assert.That(preview!.ShapeKind).IsEqualTo(expectedKind);
            await Assert.That(preview.Points).Count().IsEqualTo(expectedPointCount);
            await Assert.That((shape.ShapeKind, shape.DocumentId, shape.Path)).IsEqualTo((expectedKind, preview.DocumentId, preview.Path));
        }
    }

    [Test]
    public async Task GetPreview_Solid_ContainsCornersOfModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = connection.Addin.Revit.Session.ActiveDocument!.Walls[0];
        var solid = await connection.OpenAsync($"{wall.Id}.Geometry[0][0]", cancellationToken);

        // Act
        var preview = await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = solid.ObjectId }, cancellationToken) as ShapePreview;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(preview!.ShapeKind).IsEqualTo(ShapeKind.Solid);
            await Assert.That(preview.Points.Select(static point => (Math.Round(point.XMillimeters, 3), Math.Round(point.YMillimeters, 3), Math.Round(point.ZMillimeters, 3))).Distinct()).Count().IsEqualTo(2 * wall.Geometry!.Solid!.Section.Loops.Sum(static loop => loop.Count)).Because("each corner of the section is at both ends of the solid");
        }
    }

    [Test]
    public async Task Delete_DrawnElement_ShapeIsVisible(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync("875211", cancellationToken);
        var face = await connection.OpenAsync("875211.Geometry[0][0].Faces[0]", cancellationToken);
        var states = ObserveStates(connection);
        await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = face.ObjectId, Style = Style }, cancellationToken);
        await states.ReadAsync(cancellationToken);

        // Act
        await connection.Client.Editing.DeleteAsync(new DeleteElementsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken);

        await connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = face.ObjectId, Style = Style with { Color = "#FF0000" } }, cancellationToken);

        // Assert
        await Assert.That(connection.Addin.Revit.Session.Shapes.Single().Looks).All(static look => look is { Red: 255, Green: 0, Blue: 0 }).Because("the drawing is a copy of the geometry");
    }

    [Test]
    public async Task Draw_ObjectWithoutGeometry_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wallType = await connection.OpenAsync("875211.WallType", cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Geometry.DrawAsync(new DrawShapeRequest { ObjectId = wallType.ObjectId, Style = Style }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = wallType.ObjectId });
    }

    private static ChannelReader<GeometryState> ObserveStates(EmulatedConnection connection)
    {
        var states = Channel.CreateUnbounded<GeometryState>();
        connection.Client.Geometry.Changed += (_, state) => states.Writer.TryWrite(state);

        return states.Reader;
    }
}

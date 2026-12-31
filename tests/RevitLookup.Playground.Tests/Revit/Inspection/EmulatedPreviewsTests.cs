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

using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

internal sealed class EmulatedPreviewsTests
{
    private const string Wall = "875211";
    private const string Material = "575211";
    private const string Room = "675211";
    private const string Solid = $"{Wall}.Geometry[0][0]";
    private const string Sample = "Samples[\"Sample 1\"]";

    [Test]
    [Arguments(Wall, PreviewKind.CompoundStructure)]
    [Arguments(Room, PreviewKind.RoomBoundary)]
    [Arguments("350211", PreviewKind.Shape)]
    [Arguments("750211", PreviewKind.Sheet)]
    [Arguments(Material, PreviewKind.Color)]
    [Arguments($"{Sample}.Image", PreviewKind.Image)]
    public async Task Open_Sample_HasKindOfPreview(string path, PreviewKind expectedKind, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Assert
        await Assert.That(openObject.PreviewKind).IsEqualTo(expectedKind);
    }

    [Test]
    [Arguments("350211", ShapeKind.BoundingBox)]
    [Arguments($"{Solid}.Faces[0]", ShapeKind.Face)]
    [Arguments($"{Solid}.Faces[0].Triangulate()", ShapeKind.Mesh)]
    [Arguments(Solid, ShapeKind.Solid)]
    [Arguments($"{Wall}.Location.Curve", ShapeKind.Curve)]
    [Arguments($"{Solid}.Faces[0].GetEdgesAsCurveLoops()[0]", ShapeKind.CurveLoop)]
    [Arguments($"{Solid}.Faces[0].Origin", ShapeKind.Point)]
    public async Task GetPreview_Geometry_ReturnsKindOfShape(string path, ShapeKind expectedKind, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Act
        var preview = await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = openObject.ObjectId }, cancellationToken);

        // Assert
        await Assert.That((preview as ShapePreview)?.ShapeKind).IsEqualTo(expectedKind);
    }

    [Test]
    public async Task GetPreview_WallAndRoom_ReturnsDrawings(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var room = await connection.OpenAsync(Room, cancellationToken);
        var width = await connection.ReadAsync(wall.ObjectId, cancellationToken, "WallType.Parameters[\"Width\"]");

        // Act
        var wallPreview = (CompoundStructurePreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = wall.ObjectId }, cancellationToken);
        var roomPreview = (RoomBoundaryPreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = room.ObjectId }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(wallPreview.Layers.Sum(static layer => layer.WidthMillimeters)).IsEqualTo(((QuantityValue)width[0].Value!).Value).Within(1e-9);
            await Assert.That(wallPreview.Layers.Select(static layer => layer.MaterialElement)).DoesNotContain(static material => material is null);
            await Assert.That(roomPreview.Loops.Single().Segments).Count().IsEqualTo(4);
        }
    }

    [Test]
    public async Task GetPreview_SheetAndMaterial_ReturnsViewsAndColor(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = connection.Addin.Revit.Session.ActiveDocument!;
        var sheet = await connection.OpenAsync($"{document.GetElements("Sheets")[0].Id}", cancellationToken);
        var material = await connection.OpenAsync($"{document.GetElements("Materials")[0].Id}", cancellationToken);

        // Act
        var sheetPreview = (SheetPreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = sheet.ObjectId }, cancellationToken);
        var materialPreview = (ColorPreview)await connection.Client.Inspection.GetPreviewAsync(new GetPreviewRequest { ObjectId = material.ObjectId }, cancellationToken);
        var viewports = (CollectionValue)(await connection.ReadAsync(sheet.ObjectId, cancellationToken, "GetAllViewports"))[0].Value!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((sheet.PreviewKind, material.PreviewKind)).IsEqualTo((PreviewKind.Sheet, PreviewKind.Color));
            await Assert.That((sheetPreview.WidthMillimeters, sheetPreview.HeightMillimeters)).IsEqualTo((841, 594));
            await Assert.That(sheetPreview.Viewports).IsNotEmpty();
            await Assert.That(sheetPreview.Viewports.Select(static viewport => viewport.Name)).IsEquivalentTo(viewports.FirstItems.Select(static item => item[..item.IndexOf(", ID", StringComparison.Ordinal)]));
            await Assert.That(materialPreview.Color).IsEqualTo("#AA5C46");
        }
    }
}

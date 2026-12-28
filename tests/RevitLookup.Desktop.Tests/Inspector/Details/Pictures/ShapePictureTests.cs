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
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

internal sealed class ShapePictureTests
{
    [Test]
    [Arguments(ShapeKind.BoundingBox, "Surface, Edges, Axes")]
    [Arguments(ShapeKind.Face, "Surface, Mesh, Normals")]
    [Arguments(ShapeKind.Mesh, "Surface, Mesh, Normals")]
    [Arguments(ShapeKind.Solid, "Surface, Edges")]
    [Arguments(ShapeKind.Curve, "Surface, Curve, Direction")]
    [Arguments(ShapeKind.CurveLoop, "Surface, Curve, Direction")]
    [Arguments(ShapeKind.Point, "Planes, XAxis, YAxis, ZAxis")]
    public async Task Create_Sample_ShowsEachPartOfOptions(ShapeKind kind, string expectedParts)
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(definition => definition.Kind == kind);

        // Act
        var picture = ShapePicture.Create(definition.Sample)!;

        // Assert
        var parts = picture.Elements.Select(static element => element.Part).Distinct().Order();

        await Assert.That(string.Join(", ", parts)).IsEqualTo(expectedParts);
        await Assert.That(parts).IsEquivalentTo(definition.Parts.Select(static part => part.Part));
    }

    [Test]
    public async Task Create_ClosedMesh_HasNoNormal()
    {
        // Arrange
        var preview = CreatePreview(ShapeKind.Mesh, [(0, 0, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1)]) with { Triangles = [0, 2, 1, 0, 1, 3, 0, 3, 2, 1, 2, 3] };

        // Act
        var picture = ShapePicture.Create(preview)!;

        // Assert
        await Assert.That(picture.Elements.Select(static element => element.Part)).DoesNotContain(ShapePart.Normals);
    }

    [Test]
    public async Task Create_Face_HasNormalInCenter()
    {
        // Arrange
        var preview = CreatePreview(ShapeKind.Face, [(0, 0, 0), (300, 0, 0), (300, 300, 0), (0, 300, 0)]) with { Triangles = [0, 1, 2, 0, 2, 3] };

        // Act
        var normal = ShapePicture.Create(preview)!.Elements.OfType<ShapeNormal>().Single();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((normal.Origin.X, normal.Origin.Y, normal.Origin.Z)).IsEqualTo((150, 150, 0));
            await Assert.That((normal.Direction.X, normal.Direction.Y, normal.Direction.Z)).IsEqualTo((0, 0, 1));
        }
    }

    [Test]
    [Arguments(ShapeKind.BoundingBox)]
    [Arguments(ShapeKind.Face)]
    [Arguments(ShapeKind.Curve)]
    [Arguments(ShapeKind.Point)]
    [Arguments(ShapeKind.UnknownFutureValue)]
    public async Task Create_NoPoints_ReturnsNull(ShapeKind kind)
    {
        // Act
        var picture = ShapePicture.Create(CreatePreview(kind, []));

        // Assert
        await Assert.That(picture).IsNull();
    }

    private static ShapePreview CreatePreview(ShapeKind kind, IReadOnlyList<(double X, double Y, double Z)> points)
    {
        return new ShapePreview
        {
            ShapeKind = kind,
            DocumentId = "d:1",
            Path = "875211",
            Points = points.Select(static point => new ShapePoint { XMillimeters = point.X, YMillimeters = point.Y, ZMillimeters = point.Z }).ToArray(),
            Triangles = [],
            Lines = []
        };
    }
}

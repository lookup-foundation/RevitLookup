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

using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Previews;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Geometry.Shapes;

internal sealed class ShapePreviewsTests
{
    [Test]
    public async Task Create_BoundingBox_ContainsTwoCornersInMillimeters()
    {
        // Act
        var preview = ShapePreviews.Create(new BoxModel(ModelVector.Zero, new ModelVector(1, 2, 3), AxisOffset: 0), "d:1", "201");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(preview.ShapeKind).IsEqualTo(ShapeKind.BoundingBox);
            await Assert.That(preview.DocumentId).IsEqualTo("d:1");
            await Assert.That(preview.Path).IsEqualTo("201");
            await Assert.That(preview.Points).IsEquivalentTo([
                new ShapePoint { XMillimeters = 0, YMillimeters = 0, ZMillimeters = 0 },
                new ShapePoint { XMillimeters = 304.8, YMillimeters = 609.6, ZMillimeters = 914.4 }
            ], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Create_Solid_ReferencesPointsOfEachFaceAndEdge()
    {
        // Arrange
        var face = new TriangleMesh([ModelVector.Zero, ModelVector.BasisX, ModelVector.BasisY], [0, 1, 2]);
        var solid = new SolidModel([face, face], [[ModelVector.Zero, ModelVector.BasisX]], ModelVector.Zero, Size: 1, Gap: 0);

        // Act
        var preview = ShapePreviews.Create(solid, "d:1", "201");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(preview.Points).Count().IsEqualTo(8);
            await Assert.That(preview.Triangles).IsEquivalentTo([0, 1, 2, 3, 4, 5], CollectionOrdering.Matching);
            await Assert.That(preview.Lines[0]).IsEquivalentTo([6, 7], CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments(ShapePreviews.MaxItemCount, ShapePreviews.MaxItemCount, 0)]
    [Arguments(ShapePreviews.MaxItemCount + 1, 0, 6)]
    public async Task Create_ManyTriangles_ContainsBoxAboveLimit(int triangleCount, int expectedTriangleCount, int expectedLineCount)
    {
        // Arrange
        var mesh = new TriangleMesh([ModelVector.Zero, ModelVector.BasisX, ModelVector.BasisY], [..Enumerable.Range(0, triangleCount * 3).Select(index => index % 3)]);
        var model = new MeshModel(mesh, [ModelVector.BasisZ, ModelVector.BasisZ, ModelVector.BasisZ], Area: 1);

        // Act
        var preview = ShapePreviews.Create(model, "d:1", "201");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(preview.Triangles.Count / 3).IsEqualTo(expectedTriangleCount);
            await Assert.That(preview.Lines).Count().IsEqualTo(expectedLineCount);
        }
    }
}

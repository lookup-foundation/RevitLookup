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

namespace RevitLookup.Backend.Tests.Geometry.Shapes;

internal sealed class ShapeDrawingTests
{
    private static readonly ModelVector[] Corners = [ModelVector.Zero, new(4, 0, 0), new(4, 3, 0)];
    private static readonly TriangleMesh Triangle = new(Corners, [0, 1, 2]);
    private static readonly ModelVector[] Normals = [ModelVector.BasisZ, ModelVector.BasisZ, ModelVector.BasisZ];

    private static readonly ShapeModel[] Models =
    [
        new BoxModel(ModelVector.Zero, new ModelVector(4, 3, 2), AxisOffset: 0.1),
        new FaceModel(Triangle, Normals, Area: 6, new ModelVector(3, 1, 0), ModelVector.BasisZ),
        new MeshModel(Triangle, Normals, Area: 6),
        new SolidModel([Triangle], [Corners], new ModelVector(2, 1.5, 0), Size: 4, Gap: 0.01),
        new CurveModel(ShapeKind.Curve, Corners),
        new CurveModel(ShapeKind.CurveLoop, [..Corners, Corners[0]]),
        new PointModel(new ModelVector(1, 2, 3))
    ];

    [Test]
    [MatrixDataSource]
    public async Task Create_EachKind_ContainsVerticesInBox([Matrix(0, 1, 2, 3, 4, 5, 6)] int modelIndex, [Matrix(true, false)] bool isLargest)
    {
        // Arrange
        var sizes = isLargest ? new ShapeSizes(Extrusion: 2, Diameter: 0.5, AxisLength: 2, Scale: 4) : new ShapeSizes(Extrusion: 0, Diameter: 0.02, AxisLength: 0.2, Scale: 1);

        // Act
        var drawing = ShapeDrawing.Create(Models[modelIndex], sizes);

        // Assert
        var outerVertices = drawing.Layers
            .SelectMany(layer => layer.CreateGeometry().Vertices)
            .Where(vertex => !IsBetween(drawing.Min.X, vertex.X, drawing.Max.X) || !IsBetween(drawing.Min.Y, vertex.Y, drawing.Max.Y) || !IsBetween(drawing.Min.Z, vertex.Z, drawing.Max.Z));

        await Assert.That(outerVertices).IsEmpty().Because("Revit fits the view to the box");
    }

    [Test]
    public async Task Create_FaceWithoutExtrusion_DrawsEveryGridLineOnce()
    {
        // Act
        var drawing = ShapeDrawing.Create(Models[1], new ShapeSizes(Extrusion: 0, Diameter: 0, AxisLength: 0, Scale: 1));

        // Assert
        var grid = drawing.Layers.Single(layer => layer.Part == ShapePart.Mesh).CreateGeometry();
        await Assert.That(grid.Indices.Length / 2).IsEqualTo(3);
    }

    [Test]
    public async Task Create_CurveWithRepeatedPoint_HasFiniteVertices()
    {
        // Arrange
        var curve = new CurveModel(ShapeKind.Curve, [ModelVector.Zero, ModelVector.Zero, new ModelVector(1, 0, 0)]);

        // Act
        var drawing = ShapeDrawing.Create(curve, new ShapeSizes(Extrusion: 0, Diameter: 0.1, AxisLength: 0, Scale: 1));

        // Assert
        var brokenVertices = drawing.Layers.SelectMany(layer => layer.CreateGeometry().Vertices).Where(vertex => double.IsNaN(vertex.Length) || double.IsInfinity(vertex.Length));
        await Assert.That(brokenVertices).IsEmpty();
    }

    private static bool IsBetween(double min, double value, double max)
    {
        return value >= min - ModelVector.Tolerance && value <= max + ModelVector.Tolerance;
    }
}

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
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Geometry.Shapes;

internal sealed class ShapeDrawingTests
{
    private static readonly ModelVector[] Corners = [ModelVector.Zero, new(4, 0, 0), new(4, 3, 0)];
    private static readonly TriangleMesh Triangle = new(Corners, [0, 1, 2]);
    private static readonly ModelVector[] Normals = [ModelVector.BasisZ, ModelVector.BasisZ, ModelVector.BasisZ];

    private static readonly ShapeSizes DefaultSizes = new(Extrusion: 0, Diameter: 0.1, AxisLength: 1, Scale: 1);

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
    [Arguments(0, ShapePart.Surface)]
    [Arguments(1, ShapePart.Surface)]
    [Arguments(2, ShapePart.Surface)]
    [Arguments(3, ShapePart.Surface)]
    [Arguments(4, ShapePart.Surface)]
    [Arguments(6, ShapePart.Planes)]
    public async Task Create_EachKind_DrawsTrianglesOnlyForSurface(int modelIndex, ShapePart surface)
    {
        // Act
        var drawing = ShapeDrawing.Create(Models[modelIndex], DefaultSizes);

        // Assert
        await Assert.That(drawing.Layers.Where(static layer => layer.IsSurface).Select(static layer => layer.Part).Distinct()).IsEquivalentTo([surface]);
    }

    [Test]
    public async Task Create_Box_DrawsSidesEdgesAndAxes()
    {
        // Act
        var drawing = ShapeDrawing.Create(Models[0], DefaultSizes);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetLayer(drawing, ShapePart.Surface).ComputeArea()).IsEqualTo(2 * (4 * 3 + 3 * 2 + 2 * 4)).Within(ModelVector.Tolerance);
            await Assert.That(GetLayer(drawing, ShapePart.Edges).GetLines().Sum(static line => (line.End - line.Start).Length)).IsEqualTo(4 * (4 + 3 + 2)).Within(ModelVector.Tolerance);
            await Assert.That(GetLayer(drawing, ShapePart.Axes).GetArrows()).IsEquivalentTo([
                (new ModelVector(-0.1, -0.1, -0.1), new ModelVector(0.9, -0.1, -0.1)),
                (new ModelVector(-0.1, -0.1, -0.1), new ModelVector(-0.1, 0.9, -0.1)),
                (new ModelVector(-0.1, -0.1, -0.1), new ModelVector(-0.1, -0.1, 0.9)),
                (new ModelVector(4.1, 3.1, 2.1), new ModelVector(3.1, 3.1, 2.1)),
                (new ModelVector(4.1, 3.1, 2.1), new ModelVector(4.1, 2.1, 2.1)),
                (new ModelVector(4.1, 3.1, 2.1), new ModelVector(4.1, 3.1, 1.1))
            ]);
        }
    }

    [Test]
    public async Task Create_SmallBox_ShortensAxes()
    {
        // Act
        var drawing = ShapeDrawing.Create(new BoxModel(ModelVector.Zero, new ModelVector(0.5, 2, 1), AxisOffset: 0), DefaultSizes);

        // Assert
        var arrows = GetLayer(drawing, ShapePart.Axes).GetArrows();
        await Assert.That(arrows[0]).IsEqualTo((ModelVector.Zero, new ModelVector(0.7, 0, 0)));
    }

    [Test]
    [Arguments(0.01, 0.01, 0.1)]
    [Arguments(0.505, 0.055, 0.55)]
    [Arguments(1, 0.1, 1)]
    public async Task Create_ExtrudedFace_DrawsNormalAboveExtrusion(double area, double offset, double length)
    {
        // Arrange
        var face = new FaceModel(Triangle, Normals, area, new ModelVector(3, 1, 0), ModelVector.BasisZ);

        // Act
        var drawing = ShapeDrawing.Create(face, DefaultSizes with { Extrusion = 0.5 });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetLayer(drawing, ShapePart.Surface).Vertices).IsEquivalentTo([new ModelVector(0, 0, 0.5), new ModelVector(4, 0, 0.5), new ModelVector(4, 3, 0.5)]);
            await Assert.That(GetLayer(drawing, ShapePart.Normals).GetArrows()).IsEquivalentTo([(new ModelVector(3, 1, 0.5 + offset).Round(), new ModelVector(3, 1, 0.5 + offset + length).Round())]);
        }
    }

    [Test]
    public async Task Create_ExtrudedMesh_ConnectsBothSidesAndDrawsNormalOfEachVertex()
    {
        // Arrange
        ModelVector[] bottom = [..Corners, new(0, 3, 0)];
        ModelVector[] top = [..bottom.Select(static corner => corner with { Z = 0.5 })];
        var mesh = new MeshModel(new TriangleMesh(bottom, [0, 1, 2, 2, 3, 0]), [..Enumerable.Repeat(ModelVector.BasisZ, 4)], Area: 12);

        // Act
        var drawing = ShapeDrawing.Create(mesh, DefaultSizes with { Extrusion = 0.5 });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetLayer(drawing, ShapePart.Mesh).GetLines()).IsEquivalentTo([
                (bottom[0], bottom[1]), (bottom[1], bottom[2]), (bottom[2], bottom[0]), (bottom[2], bottom[3]), (bottom[3], bottom[0]), (bottom[0], bottom[2]),
                (top[0], top[1]), (top[1], top[2]), (top[2], top[0]), (top[2], top[3]), (top[3], top[0]), (top[0], top[2]),
                (bottom[0], top[0]), (bottom[1], top[1]), (bottom[2], top[2]), (bottom[3], top[3])
            ]);

            await Assert.That(GetLayer(drawing, ShapePart.Normals).GetArrows()).IsEquivalentTo(bottom.Select(static corner => (corner with { Z = 0.6 }, corner with { Z = 1.6 })));
        }
    }

    [Test]
    [Arguments(1, 1.5)]
    [Arguments(3, 3)]
    public async Task Create_Solid_ScalesFacesAndEdgesFromCenter(double scale, double factor)
    {
        // Arrange
        var secondFace = new TriangleMesh([new ModelVector(0, 0, 2), new ModelVector(4, 0, 2), new ModelVector(4, 4, 2)], [2, 1, 0]);
        var solid = new SolidModel([Triangle, secondFace], [[ModelVector.Zero, new ModelVector(4, 0, 0)], Corners], new ModelVector(2, 2, 1), Size: 4, Gap: 2);

        // Act
        var drawing = ShapeDrawing.Create(solid, DefaultSizes with { Scale = scale });

        // Assert
        var surface = GetLayer(drawing, ShapePart.Surface);
        var edges = GetLayer(drawing, ShapePart.Edges).GetLines();

        using (Assert.Multiple())
        {
            await Assert.That(surface.Indices.Skip(3).Select(index => surface.Vertices[index])).IsEquivalentTo([
                new ModelVector(2 + 2 * factor, 2 + 2 * factor, 1 + factor),
                new ModelVector(2 + 2 * factor, 2 - 2 * factor, 1 + factor),
                new ModelVector(2 - 2 * factor, 2 - 2 * factor, 1 + factor)
            ], CollectionOrdering.Matching);

            await Assert.That(edges.Select(static line => (line.End - line.Start).Length)).IsEquivalentTo([4 * factor, 4 * factor, 3 * factor]);
            await Assert.That(drawing.Min).IsEqualTo(new ModelVector(2 - 2 * factor, 2 - 2 * factor, 1 - factor));
            await Assert.That(drawing.Max).IsEqualTo(new ModelVector(2 + 2 * factor, 2 + 2 * factor, 1 + factor));
        }
    }

    [Test]
    [Arguments(4, 0, 0, 1)]
    [Arguments(0, 0.5, 0, 0.3)]
    [Arguments(-4, 0, 0, 1)]
    public async Task Create_Curve_DrawsDirectionAboveMiddleOfTube(double x, double y, double z, double length)
    {
        // Arrange
        const double diameter = 0.25;
        const double tubeOffset = 0.1;
        var end = new ModelVector(x, y, z);

        // Act
        var drawing = ShapeDrawing.Create(new CurveModel(ShapeKind.Curve, [ModelVector.Zero, end]), DefaultSizes with { Diameter = diameter });

        // Assert
        var (arrowStart, arrowEnd) = GetLayer(drawing, ShapePart.Direction).GetArrows().Single();

        using (Assert.Multiple())
        {
            await Assert.That((arrowEnd - arrowStart).Round()).IsEqualTo((end.Normalize() * length).Round());
            await Assert.That(((arrowStart + arrowEnd) * 0.5).Round()).IsEqualTo(new ModelVector(x / 2, y / 2, diameter / 2 + tubeOffset));
        }
    }

    [Test]
    [Arguments(0.5, 0.9)]
    [Arguments(2, 2.8)]
    public async Task Create_Point_CrossesPlanesAndAxesInPoint(double axisLength, double arrowLength)
    {
        // Arrange
        var position = new ModelVector(1, 2, 3);

        // Act
        var drawing = ShapeDrawing.Create(new PointModel(position), DefaultSizes with { AxisLength = axisLength });

        // Assert
        var planes = drawing.Layers.Where(static layer => layer.Part == ShapePart.Planes).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(planes.Select(static plane => plane.CreateGeometry().ComputeArea())).IsEquivalentTo(Enumerable.Repeat(4 * axisLength * axisLength, 3));
            await Assert.That(planes.Select(static plane => GetMiddle(plane.CreateGeometry().Vertices))).IsEquivalentTo(Enumerable.Repeat(position, 3));
            await Assert.That(GetLayer(drawing, ShapePart.XAxis).GetArrows()).IsEquivalentTo([(position with { X = Math.Round(1 - arrowLength, 9) }, position with { X = Math.Round(1 + arrowLength, 9) })]);
            await Assert.That(GetLayer(drawing, ShapePart.YAxis).GetArrows()).IsEquivalentTo([(position with { Y = Math.Round(2 - arrowLength, 9) }, position with { Y = Math.Round(2 + arrowLength, 9) })]);
            await Assert.That(GetLayer(drawing, ShapePart.ZAxis).GetArrows()).IsEquivalentTo([(position with { Z = Math.Round(3 - arrowLength, 9) }, position with { Z = Math.Round(3 + arrowLength, 9) })]);
        }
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

    private static LayerGeometry GetLayer(ShapeDrawing drawing, ShapePart part)
    {
        return drawing.Layers.Single(layer => layer.Part == part).CreateGeometry();
    }

    private static ModelVector GetMiddle(ModelVector[] vertices)
    {
        return new ModelVector(vertices.Average(static vertex => vertex.X), vertices.Average(static vertex => vertex.Y), vertices.Average(static vertex => vertex.Z)).Round();
    }

    private static bool IsBetween(double min, double value, double max)
    {
        return value >= min - ModelVector.Tolerance && value <= max + ModelVector.Tolerance;
    }
}

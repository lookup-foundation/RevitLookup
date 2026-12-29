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

namespace RevitLookup.Backend.Tests.Geometry.Released;

/// <summary>
///     Compares the drawings with the ones of the released version for the same geometry.
/// </summary>
internal sealed class ReleasedDrawingTests
{
    private const double MillimetersInFoot = 304.8;

    [Test]
    [Arguments(0.2, 0.3, 0.1)]
    [Arguments(1, 1, 2)]
    [Arguments(30, 5, 0.01)]
    public async Task Create_BoundingBox_HasReleasedLayers(double width, double depth, double height)
    {
        // Arrange
        var min = new XYZ(-3, 4, 11);
        var box = new BoundingBoxXYZ { Min = min, Max = min + new XYZ(width, depth, height), Transform = Transform.CreateTranslation(new XYZ(5, 6, 7)) };
        var corners = new[] { box.Min, box.Max }.Select(box.Transform.OfPoint).ToModel();

        // Act
        var drawing = Create(new BoxModel(corners[0], corners[1], RevitApiContext.Application.ShortCurveTolerance));

        // Assert
        await AssertEqualAsync(drawing, ReleasedServers.MapBoundingBox(box));
    }

    [Test]
    [Arguments(0.05, 0)]
    [Arguments(0.8, 100)]
    [Arguments(40, 600)]
    public async Task Create_Face_HasReleasedLayers(double size, double extrusionMillimeters)
    {
        // Arrange
        var mesh = SampleShapes.CreateSurface(cellCount: 6, size, DistributionOfNormals.AtEachPoint);
        var triangles = mesh.ToModel();
        var area = size * size;
        var center = new XYZ(1, 2, 3);
        var normal = new XYZ(1, -2, 0.5).Normalize();

        // Act
        var drawing = Create(new FaceModel(triangles, mesh.GetVertexNormals(triangles), area, center.ToModel(), normal.ToModel()), extrusionMillimeters: extrusionMillimeters);

        // Assert
        await AssertEqualAsync(drawing, ReleasedServers.MapFace(mesh, area, center, normal, extrusionMillimeters / MillimetersInFoot));
    }

    [Test]
    [MatrixDataSource]
    public async Task Create_Mesh_HasReleasedLayers([Matrix(0.05, 0.8, 40)] double size, [Matrix(0d, 250d)] double extrusionMillimeters, [Matrix("AtEachPoint", "OnePerFace", "OnEachFacet")] string distribution)
    {
        // Arrange
        var mesh = SampleShapes.CreateSurface(cellCount: 6, size, (DistributionOfNormals)Enum.Parse(typeof(DistributionOfNormals), distribution));
        var triangles = mesh.ToModel();

        // Act
        var drawing = Create(new MeshModel(triangles, mesh.GetVertexNormals(triangles), triangles.ComputeArea()), extrusionMillimeters: extrusionMillimeters);

        // Assert
        await AssertEqualAsync(drawing, ReleasedServers.MapMesh(mesh, extrusionMillimeters / MillimetersInFoot));
    }

    [Test]
    [Arguments(100)]
    [Arguments(125)]
    [Arguments(400)]
    public async Task Create_Solid_HasReleasedLayers(int scalePercent)
    {
        // Arrange
        var solid = SampleShapes.CreateBox(new XYZ(10, -4, 2), new XYZ(12, 9, 3));

        // Act
        var drawing = Create(solid.ToModel(), scalePercent: scalePercent);

        // Assert
        await AssertEqualAsync(drawing, ReleasedServers.MapSolid(solid, scalePercent / 100d));
    }

    [Test]
    [MatrixDataSource]
    public async Task Create_Curve_HasReleasedLayers([Matrix("Arc", "SmallArc", "Vertical", "Down", "AlongX", "AlongY")] string curve, [Matrix(5d, 50d, 150d)] double diameterMillimeters)
    {
        // Arrange
        XYZ[] points = curve switch
        {
            "Arc" => SampleShapes.CreateArc(pointCount: 9, radius: 6),
            "SmallArc" => SampleShapes.CreateArc(pointCount: 9, radius: 0.3),
            "Vertical" => [XYZ.Zero, new XYZ(0, 0, 5)],
            "Down" => [new XYZ(1, 1, 5), new XYZ(1, 1, 4.5)],
            "AlongX" => [XYZ.Zero, new XYZ(4, 0, 0)],
            _ => [XYZ.Zero, new XYZ(0, 4, 0), new XYZ(0, 5, 1)]
        };

        // Act
        var drawing = Create(new CurveModel(ShapeKind.Curve, points.ToModel()), diameterMillimeters: diameterMillimeters);

        // Assert
        await AssertEqualAsync(drawing, ReleasedServers.MapPolyline(points, diameterMillimeters / MillimetersInFoot));
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Create_CurveLoop_HasReleasedLayers(bool isOpen)
    {
        // Arrange
        List<XYZ[]> curves =
        [
            [XYZ.Zero, new XYZ(6, 0, 0)],
            [new XYZ(6, 0, 0), new XYZ(7, 2, 0), new XYZ(6, 4, 0)],
            [new XYZ(6, 4, 0), new XYZ(0, 4, 0)]
        ];

        if (!isOpen)
        {
            curves.Add([new XYZ(0, 4, 0), XYZ.Zero]);
        }

        // Act
        var drawing = Create(CurveModel.CreateLoop(curves.Select(curve => curve.ToModel()), isOpen), diameterMillimeters: 50);

        // Assert
        await AssertEqualAsync(drawing, ReleasedServers.MapPolyline(ReleasedServers.CollectVertices(curves, isOpen), 50 / MillimetersInFoot));
    }

    [Test]
    [Arguments(50)]
    [Arguments(600)]
    public async Task Create_Point_HasReleasedLayers(double axisLengthMillimeters)
    {
        // Arrange
        ShapePart[] axisParts = [ShapePart.XAxis, ShapePart.YAxis, ShapePart.ZAxis];
        var point = new XYZ(3, -8, 1);
        var (planes, axes) = ReleasedServers.MapPoint(point, axisLengthMillimeters / MillimetersInFoot);

        // Act
        var drawing = Create(new PointModel(point.ToModel()), axisLengthMillimeters: axisLengthMillimeters);

        // Assert
        using (Assert.Multiple())
        {
            for (var i = 0; i < axisParts.Length; i++)
            {
                await AssertEqualAsync(drawing.Layers.Single(layer => layer.Part == ShapePart.Planes && layer.ColorPart == axisParts[i]), [planes[i]]);
                await AssertEqualAsync(drawing.Layers.Single(layer => layer.Part == axisParts[i]), [axes[i]]);
            }
        }
    }

    private static ShapeDrawing Create(ShapeModel model, double? extrusionMillimeters = null, double? diameterMillimeters = null, double? axisLengthMillimeters = null, int? scalePercent = null)
    {
        return ShapeDrawing.Create(model, ShapeSizes.FromStyle(new ShapeStyle
        {
            Color = "#1E90FF",
            TransparencyPercent = 0,
            ExtrusionMillimeters = extrusionMillimeters,
            DiameterMillimeters = diameterMillimeters,
            AxisLengthMillimeters = axisLengthMillimeters,
            ScalePercent = scalePercent
        }));
    }

    private static async Task AssertEqualAsync(ShapeDrawing drawing, Dictionary<ShapePart, RenderingBufferStorage[]> releasedBuffers)
    {
        using (Assert.Multiple())
        {
            await Assert.That(drawing.Layers.Select(layer => layer.Part)).IsEquivalentTo(releasedBuffers.Keys);

            foreach (var layer in drawing.Layers)
            {
                await AssertEqualAsync(layer, releasedBuffers[layer.Part]);
            }
        }
    }

    // The released grid draws every line twice if the extrusion is 0, therefore the comparison ignores repeated lines and lines without a length
    private static async Task AssertEqualAsync(ShapeLayer layer, RenderingBufferStorage[] releasedBuffers)
    {
        var geometry = layer.CreateGeometry();
        var size = layer.IsSurface ? 3 : 2;
        var primitives = CreatePrimitives([..geometry.Indices.Select(index => geometry.Vertices[index])], size);
        var releasedPrimitives = CreatePrimitives([..releasedBuffers.SelectMany(buffer => buffer.IndexBuffer.Indices.Select(index => buffer.VertexBuffer.Vertices[index].ToModel()))], size);

        await Assert.That(primitives).IsNotEmpty().Because($"the layer {layer.Part} has vertices");
        await Assert.That(primitives.SetEquals(releasedPrimitives)).IsTrue().Because($"the layer {layer.Part} has {primitives.Except(releasedPrimitives).Count()} different primitives of {primitives.Count}");
    }

    private static HashSet<(ModelVector, ModelVector, ModelVector)> CreatePrimitives(ModelVector[] points, int size)
    {
        var primitives = new HashSet<(ModelVector, ModelVector, ModelVector)>();
        for (var i = 0; i < points.Length; i += size)
        {
            var (start, end) = (Round(points[i]), Round(points[i + 1]));
            if (start != end)
            {
                primitives.Add((start, end, Round(points[i + size - 1])));
            }
        }

        return primitives;
    }

    private static ModelVector Round(ModelVector point)
    {
        return new ModelVector(RoundCoordinate(point.X), RoundCoordinate(point.Y), RoundCoordinate(point.Z));

        // The sum converts the negative zero
        static double RoundCoordinate(double value) => Math.Round(value, 9) + 0;
    }
}

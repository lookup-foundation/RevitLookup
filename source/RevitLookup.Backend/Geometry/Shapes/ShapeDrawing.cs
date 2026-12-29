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

namespace RevitLookup.Backend.Geometry.Shapes;

/// <summary>
///     Represents the layers that a view contains for a shape.
/// </summary>
/// <param name="layers">The layers in the order of their drawing.</param>
/// <param name="min">The corner of the box around the drawing with the smallest coordinates.</param>
/// <param name="max">The corner of the box around the drawing with the largest coordinates.</param>
internal sealed class ShapeDrawing(IReadOnlyList<ShapeLayer> layers, ModelVector min, ModelVector max)
{
    private static readonly int[] BoxTriangles =
    [
        0, 1, 2, 2, 3, 0,
        4, 5, 6, 6, 7, 4,
        0, 4, 5, 5, 1, 0,
        1, 5, 6, 6, 2, 1,
        2, 6, 7, 7, 3, 2,
        3, 7, 4, 4, 0, 3
    ];

    private static readonly int[] BoxEdges =
    [
        0, 1, 1, 2, 2, 3, 3, 0,
        4, 5, 5, 6, 6, 7, 7, 4,
        0, 4, 1, 5, 2, 6, 3, 7
    ];

    /// <summary>
    ///     Gets the layers in the order of their drawing.
    /// </summary>
    public IReadOnlyList<ShapeLayer> Layers => layers;

    /// <summary>
    ///     Gets the corner of the box around the drawing with the smallest coordinates.
    /// </summary>
    public ModelVector Min => min;

    /// <summary>
    ///     Gets the corner of the box around the drawing with the largest coordinates.
    /// </summary>
    public ModelVector Max => max;

    /// <summary>
    ///     Creates the drawing of a geometry.
    /// </summary>
    /// <param name="model">The geometry.</param>
    /// <param name="sizes">The sizes.</param>
    /// <returns>The drawing. The layers calculate their vertices later.</returns>
    public static ShapeDrawing Create(ShapeModel model, ShapeSizes sizes)
    {
        return model switch
        {
            BoxModel box => CreateBox(box),
            FaceModel face => CreateFace(face, sizes.Extrusion),
            MeshModel mesh => CreateMesh(mesh, sizes.Extrusion),
            SolidModel solid => CreateSolid(solid, sizes.Scale),
            CurveModel curve => CreateCurve(curve, sizes.Diameter),
            PointModel point => CreatePoint(point, sizes.AxisLength)
        };
    }

    private static ShapeDrawing CreateBox(BoxModel box)
    {
        var (min, max, axisOffset) = (box.Min, box.Max, box.AxisOffset);
        var axisLength = Interpolation.GetAxisLength(box);
        ShapeLayer[] layers =
        [
            new(ShapePart.Surface, isSurface: true, () => new LayerGeometry(CreateCorners(min, max), BoxTriangles)),
            new(ShapePart.Edges, isSurface: false, () => new LayerGeometry(CreateCorners(min, max), BoxEdges)),
            new(ShapePart.Axes, isSurface: false, CreateAxes)
        ];

        return Create(layers, [min, max], margin: axisOffset + axisLength);

        LayerGeometry CreateAxes()
        {
            var offset = new ModelVector(axisOffset, axisOffset, axisOffset);
            var minOrigin = min - offset;
            var maxOrigin = max + offset;

            return LineBuilder.CreateArrows(
                new Arrow(minOrigin, ModelVector.BasisX, axisLength),
                new Arrow(minOrigin, ModelVector.BasisY, axisLength),
                new Arrow(minOrigin, ModelVector.BasisZ, axisLength),
                new Arrow(maxOrigin, -ModelVector.BasisX, axisLength),
                new Arrow(maxOrigin, -ModelVector.BasisY, axisLength),
                new Arrow(maxOrigin, -ModelVector.BasisZ, axisLength));
        }
    }

    private static ShapeDrawing CreateFace(FaceModel face, double extrusion)
    {
        var offset = Interpolation.GetNormalOffset(face.Area) + extrusion;
        var length = Interpolation.GetNormalLength(face.Area);
        ShapeLayer[] layers =
        [
            new(ShapePart.Surface, isSurface: true, () => new LayerGeometry(OffsetVertices(face.Mesh, face.VertexNormals, extrusion), face.Mesh.Indices)),
            new(ShapePart.Mesh, isSurface: false, () => CreateGrid(face.Mesh, face.VertexNormals, extrusion)),
            new(ShapePart.Normals, isSurface: false, () => LineBuilder.CreateArrows(new Arrow(face.Center + face.Normal * offset, face.Normal, length)))
        ];

        return Create(layers, face.Mesh.Vertices, margin: offset + length);
    }

    private static ShapeDrawing CreateMesh(MeshModel mesh, double extrusion)
    {
        var offset = Interpolation.GetNormalOffset(mesh.Area) + extrusion;
        var length = Interpolation.GetNormalLength(mesh.Area);
        ShapeLayer[] layers =
        [
            new(ShapePart.Surface, isSurface: true, () => new LayerGeometry(OffsetVertices(mesh.Mesh, mesh.VertexNormals, extrusion), mesh.Mesh.Indices)),
            new(ShapePart.Mesh, isSurface: false, () => CreateGrid(mesh.Mesh, mesh.VertexNormals, extrusion)),
            new(ShapePart.Normals, isSurface: false, CreateNormals)
        ];

        return Create(layers, mesh.Mesh.Vertices, margin: offset + length);

        LayerGeometry CreateNormals()
        {
            var vertices = mesh.Mesh.Vertices;
            var builder = new LineBuilder(vertices.Length * LineBuilder.ArrowVertexCount, vertices.Length * LineBuilder.ArrowLineCount);
            for (var i = 0; i < vertices.Length; i++)
            {
                var normal = mesh.VertexNormals[i];
                builder.AddArrow(new Arrow(vertices[i] + normal * offset, normal, length));
            }

            return builder.ToGeometry();
        }
    }

    private static ShapeDrawing CreateSolid(SolidModel solid, double scale)
    {
        // At the size of the solid, the drawing and the faces of the element would overlap in the view
        var factor = scale == 1 ? (solid.Size + solid.Gap) / solid.Size : scale;
        ShapeLayer[] layers =
        [
            new(ShapePart.Surface, isSurface: true, CreateFaces),
            new(ShapePart.Edges, isSurface: false, CreateEdges)
        ];

        return Create(layers, solid.Faces.Select(static face => face.Vertices).Concat(solid.Edges).SelectMany(static points => points).Select(Scale), margin: 0);

        LayerGeometry CreateFaces()
        {
            var vertices = new ModelVector[solid.Faces.Sum(static face => face.Vertices.Length)];
            var indices = new int[solid.Faces.Sum(static face => face.Indices.Length)];
            var vertexCount = 0;
            var indexCount = 0;

            foreach (var face in solid.Faces)
            {
                foreach (var index in face.Indices)
                {
                    indices[indexCount++] = vertexCount + index;
                }

                foreach (var vertex in face.Vertices)
                {
                    vertices[vertexCount++] = Scale(vertex);
                }
            }

            return new LayerGeometry(vertices, indices);
        }

        LayerGeometry CreateEdges()
        {
            var builder = new LineBuilder(solid.Edges.Sum(static edge => edge.Length), solid.Edges.Sum(static edge => edge.Length - 1));
            foreach (var edge in solid.Edges)
            {
                builder.AddPolyline(Array.ConvertAll(edge, Scale));
            }

            return builder.ToGeometry();
        }

        ModelVector Scale(ModelVector vertex)
        {
            return solid.Center + (vertex - solid.Center) * factor;
        }
    }

    private static ShapeDrawing CreateCurve(CurveModel curve, double diameter)
    {
        var points = curve.Points;
        var arrowOffset = Interpolation.GetTubeOffset(diameter) + diameter / 2;
        ShapeLayer[] layers =
        [
            new(ShapePart.Surface, isSurface: true, () => new Tube(points, diameter).CreateSurface()),
            new(ShapePart.Curve, isSurface: false, () => new Tube(points, diameter).CreateLines()),
            new(ShapePart.Direction, isSurface: false, CreateDirections)
        ];

        return Create(layers, points, margin: arrowOffset + LineBuilder.MaxArrowHeadSize / 2);

        LayerGeometry CreateDirections()
        {
            var builder = new LineBuilder((points.Length - 1) * LineBuilder.ArrowVertexCount, (points.Length - 1) * LineBuilder.ArrowLineCount);
            for (var i = 0; i < points.Length - 1; i++)
            {
                builder.AddArrow(CreateDirection(points[i], points[i + 1], arrowOffset));
            }

            return builder.ToGeometry();
        }
    }

    private static Arrow CreateDirection(ModelVector start, ModelVector end, double arrowOffset)
    {
        var segment = end - start;
        var direction = segment.Normalize();
        var offset = ModelVector.BasisX.Cross(direction).Normalize() * arrowOffset;
        if (offset.IsZero)
        {
            offset = ModelVector.BasisY.Cross(direction).Normalize() * arrowOffset;
        }

        // The arrows are above the tube
        if (offset.Z < 0)
        {
            offset = -offset;
        }

        var length = segment.Length > 1 ? 1 : segment.Length * 0.6;

        return new Arrow((start + end) * 0.5 + offset - direction * (length / 2), direction, length);
    }

    private static ShapeDrawing CreatePoint(PointModel point, double axisLength)
    {
        var arrowLength = axisLength + (axisLength > 1 ? 0.8 : axisLength * 0.8);
        ShapeLayer[] layers =
        [
            CreatePlane(ShapePart.XAxis, ModelVector.BasisX, ModelVector.BasisY),
            CreatePlane(ShapePart.YAxis, ModelVector.BasisY, ModelVector.BasisZ),
            CreatePlane(ShapePart.ZAxis, ModelVector.BasisZ, ModelVector.BasisX),
            CreateAxis(ShapePart.XAxis, ModelVector.BasisX),
            CreateAxis(ShapePart.YAxis, ModelVector.BasisY),
            CreateAxis(ShapePart.ZAxis, ModelVector.BasisZ)
        ];

        return Create(layers, [point.Position], margin: arrowLength);

        ShapeLayer CreatePlane(ShapePart axis, ModelVector direction, ModelVector side)
        {
            return new ShapeLayer(ShapePart.Planes, isSurface: true, () =>
            {
                var start = point.Position - direction * axisLength;
                var end = point.Position + direction * axisLength;
                var halfSide = side * axisLength;

                return new LayerGeometry([start - halfSide, start + halfSide, end - halfSide, end + halfSide], [0, 1, 2, 1, 2, 3]);
            }) { ColorPart = axis };
        }

        ShapeLayer CreateAxis(ShapePart axis, ModelVector direction)
        {
            return new ShapeLayer(axis, isSurface: false, () => LineBuilder.CreateArrows(new Arrow(point.Position - direction * arrowLength, direction, 2 * arrowLength)));
        }
    }

    private static ShapeDrawing Create(IReadOnlyList<ShapeLayer> layers, IEnumerable<ModelVector> points, double margin)
    {
        var min = new ModelVector(double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity);
        var max = new ModelVector(double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity);

        foreach (var point in points)
        {
            min = new ModelVector(Math.Min(min.X, point.X), Math.Min(min.Y, point.Y), Math.Min(min.Z, point.Z));
            max = new ModelVector(Math.Max(max.X, point.X), Math.Max(max.Y, point.Y), Math.Max(max.Z, point.Z));
        }

        var offset = new ModelVector(margin, margin, margin);

        return new ShapeDrawing(layers, min - offset, max + offset);
    }

    /// <summary>
    ///     Returns the corners of a box.
    /// </summary>
    /// <param name="min">The first corner.</param>
    /// <param name="max">The opposite corner.</param>
    /// <returns>The four corners at the bottom and the four corners above them.</returns>
    public static ModelVector[] CreateCorners(ModelVector min, ModelVector max)
    {
        return
        [
            new ModelVector(min.X, min.Y, min.Z),
            new ModelVector(max.X, min.Y, min.Z),
            new ModelVector(max.X, max.Y, min.Z),
            new ModelVector(min.X, max.Y, min.Z),
            new ModelVector(min.X, min.Y, max.Z),
            new ModelVector(max.X, min.Y, max.Z),
            new ModelVector(max.X, max.Y, max.Z),
            new ModelVector(min.X, max.Y, max.Z)
        ];
    }

    private static ModelVector[] OffsetVertices(TriangleMesh mesh, ModelVector[] normals, double distance)
    {
        var vertices = mesh.Vertices;
        if (distance == 0)
        {
            return vertices;
        }

        var offsetVertices = new ModelVector[vertices.Length];
        for (var i = 0; i < vertices.Length; i++)
        {
            offsetVertices[i] = vertices[i] + normals[i] * distance;
        }

        return offsetVertices;
    }

    private static LayerGeometry CreateGrid(TriangleMesh mesh, ModelVector[] normals, double extrusion)
    {
        var vertexCount = mesh.Vertices.Length;
        var sides = CreateTriangleSides(mesh.Indices);
        if (extrusion == 0)
        {
            return new LayerGeometry(mesh.Vertices, sides);
        }

        // The grid of an extrusion contains the sides at the surface, the sides at the distance, and the lines between them
        var indices = new int[sides.Length * 2 + vertexCount * 2];
        var index = sides.Length * 2;
        sides.CopyTo(indices, 0);

        for (var i = 0; i < sides.Length; i++)
        {
            indices[sides.Length + i] = sides[i] + vertexCount;
        }

        for (var i = 0; i < vertexCount; i++)
        {
            indices[index++] = i;
            indices[index++] = i + vertexCount;
        }

        return new LayerGeometry([..mesh.Vertices, ..OffsetVertices(mesh, normals, extrusion)], indices);
    }

    private static int[] CreateTriangleSides(int[] triangles)
    {
        var sides = new int[triangles.Length * 2];

        for (var i = 0; i < triangles.Length; i += 3)
        {
            var side = i * 2;
            sides[side] = triangles[i];
            sides[side + 1] = triangles[i + 1];
            sides[side + 2] = triangles[i + 1];
            sides[side + 3] = triangles[i + 2];
            sides[side + 4] = triangles[i + 2];
            sides[side + 5] = triangles[i];
        }

        return sides;
    }
}

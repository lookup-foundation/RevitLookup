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

using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Backend.Geometry.Shapes;

/// <summary>
///     Creates the pictures of the geometry for the window.
/// </summary>
internal static class ShapePreviews
{
    /// <summary>
    ///     The number of the triangles or of the points of the lines above which a picture contains only the box around the geometry.
    /// </summary>
    /// <remarks>The window draws a mesh of this size in 7 milliseconds and draws it again for each step of a slider. This is less than half of a frame at 60 Hz. The message has about 260 KB.</remarks>
    public const int MaxItemCount = 5_000;

    private const double MillimetersInFoot = 304.8;

    private static readonly int[][] BoxEdges =
    [
        [0, 1, 2, 3, 0],
        [4, 5, 6, 7, 4],
        [0, 4],
        [1, 5],
        [2, 6],
        [3, 7]
    ];

    /// <summary>
    ///     Creates the picture of a geometry.
    /// </summary>
    /// <param name="model">The geometry.</param>
    /// <param name="documentId">The identifier of the document of the object.</param>
    /// <param name="path">The path that opens the object.</param>
    /// <returns>The data of the picture.</returns>
    public static ShapePreview Create(ShapeModel model, string documentId, string path)
    {
        return model switch
        {
            BoxModel box => Create([box.Min, box.Max], [], []),
            FaceModel face => CreateSurface([face.Mesh], []),
            MeshModel mesh => CreateSurface([mesh.Mesh], []),
            SolidModel solid => CreateSurface(solid.Faces, solid.Edges),
            CurveModel curve => CreateSurface([], [curve.Points]),
            PointModel point => Create([point.Position], [], [])
        };

        ShapePreview CreateSurface(IReadOnlyList<TriangleMesh> meshes, IReadOnlyList<ModelVector[]> lines)
        {
            if (meshes.Sum(static mesh => mesh.TriangleCount) > MaxItemCount || lines.Sum(static line => line.Length) > MaxItemCount)
            {
                var drawing = ShapeDrawing.Create(model, default(ShapeSizes) with { Scale = 1 });

                return Create(ShapeDrawing.CreateCorners(drawing.Min, drawing.Max), [], BoxEdges);
            }

            var points = new List<ModelVector>();
            var triangles = new List<int>();
            var lineIndices = new List<IReadOnlyList<int>>();

            foreach (var mesh in meshes)
            {
                triangles.AddRange(mesh.Indices.Select(index => index + points.Count));
                points.AddRange(mesh.Vertices);
            }

            foreach (var line in lines)
            {
                lineIndices.Add([..Enumerable.Range(points.Count, line.Length)]);
                points.AddRange(line);
            }

            return Create(points, triangles, lineIndices);
        }

        ShapePreview Create(IReadOnlyList<ModelVector> points, IReadOnlyList<int> triangles, IReadOnlyList<IReadOnlyList<int>> lines)
        {
            return new ShapePreview
            {
                ShapeKind = model.Kind,
                DocumentId = documentId,
                Path = path,
                Points = [..points.Select(ConvertPoint)],
                Triangles = triangles,
                Lines = lines
            };
        }
    }

    private static ShapePoint ConvertPoint(ModelVector point)
    {
        return new ShapePoint { XMillimeters = Convert(point.X), YMillimeters = Convert(point.Y), ZMillimeters = Convert(point.Z) };

        // The third decimal place is far below a pixel, and shorter numbers make the message smaller
        static double Convert(double feet) => Math.Round(feet * MillimetersInFoot, 3);
    }
}

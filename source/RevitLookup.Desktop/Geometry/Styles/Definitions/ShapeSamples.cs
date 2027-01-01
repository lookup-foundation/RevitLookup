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

namespace RevitLookup.Desktop.Geometry.Styles.Definitions;

/// <summary>
///     Contains the examples of the geometry for the settings.
/// </summary>
internal static class ShapeSamples
{
    /// <summary>
    ///     Gets a box.
    /// </summary>
    public static ShapePreview Box { get; } = Create(ShapeKind.BoundingBox, [(0, 0, 0), (4, 3, 2)]);

    /// <summary>
    ///     Gets a vertical face of 1200 × 900 mm with two triangles.
    /// </summary>
    public static ShapePreview Face { get; } = Create(ShapeKind.Face, [(0, 0, 0), (4, 0, 0), (4, 0, 3), (0, 0, 3)], unitMillimeters: 300) with
    {
        Triangles =
        [
            0, 1, 2,
            0, 2, 3
        ]
    };

    /// <summary>
    ///     Gets a terrain of 2 × 2 m with a hill, a valley, and 200 triangles.
    /// </summary>
    /// <remarks>
    ///     The radius of the valley is larger than 1.1 m.
    ///     An extrusion that is larger than this radius folds the surface, and the maximum of <see cref="SizeDefinition.Extrusion" /> is 600 mm.
    /// </remarks>
    public static ShapePreview Mesh { get; } = CreateTerrain();

    /// <summary>
    ///     Gets an I-beam with the profile HE 100 M of <see href="https://www.stad.fr/en/sections-products-ranges-he">EN 10365</see> and a length of 150 mm.
    /// </summary>
    public static ShapePreview Solid { get; } = CreateBeam();

    /// <summary>
    ///     Gets a curve of three segments with a length of 2.6 m.
    /// </summary>
    public static ShapePreview Curve { get; } = Create(ShapeKind.Curve, [(0, 0, 0), (3, 1, 0), (4, 4, 0), (8, 4, 0)], unitMillimeters: 250) with
    {
        Lines = [[0, 1, 2, 3]]
    };

    /// <summary>
    ///     Gets a closed chain of four curves of 900 × 600 mm.
    /// </summary>
    public static ShapePreview CurveLoop { get; } = Create(ShapeKind.CurveLoop, [(0, 0, 0), (6, 0, 0), (6, 4, 0), (0, 4, 0)], unitMillimeters: 150) with
    {
        Lines = [[0, 1, 2, 3, 0]]
    };

    /// <summary>
    ///     Gets a point.
    /// </summary>
    public static ShapePreview Point { get; } = Create(ShapeKind.Point, [(0, 0, 0)]);

    private static ShapePreview CreateTerrain()
    {
        const int pointsPerSide = 11;

        var points =
            from row in Enumerable.Range(0, pointsPerSide)
            from column in Enumerable.Range(0, pointsPerSide)
            select ((double)column, (double)row, 1.4 * Math.Sin((column + 0.5) * 0.4) * Math.Cos((row - 2) * 0.3));

        var triangles =
            from row in Enumerable.Range(0, pointsPerSide - 1)
            from column in Enumerable.Range(0, pointsPerSide - 1)
            let corner = row * pointsPerSide + column
            from index in (int[]) [corner, corner + 1, corner + pointsPerSide + 1, corner, corner + pointsPerSide + 1, corner + pointsPerSide]
            select index;

        return Create(ShapeKind.Mesh, points, unitMillimeters: 200) with { Triangles = triangles.ToArray() };
    }

    private static ShapePreview CreateBeam()
    {
        const double height = 120;
        const double halfWidth = 53;
        const double halfWebThickness = 6;
        const double flangeThickness = 20;
        const double filletRadius = 12;
        const double length = 150;
        const int filletSegments = 6;

        // The profile is counterclockwise from its lower right corner, and a half turn assigns the point i to the point i + 18
        var fillet = Enumerable.Range(0, filletSegments + 1)
            .Select(static segment => Math.SinCos(segment * Math.PI / 2 / filletSegments))
            .Select(static angle => (X: halfWebThickness + filletRadius * (1 - angle.Sin), Z: flangeThickness + filletRadius * (1 - angle.Cos)));

        (double X, double Z)[] quarter = [(halfWidth, 0), (halfWidth, flangeThickness), ..fillet];
        (double X, double Z)[] half = [..quarter, ..quarter.Reverse().Select(static point => (point.X, height - point.Z))];
        (double X, double Z)[] profile = [..half, ..half.Select(static point => (-point.X, height - point.Z))];

        var count = profile.Length;
        var last = count - 1;
        int[] flange = [0, 1, 2, 0, 2, last - 2, 0, last - 2, last - 1, 0, last - 1, last];
        var web = Enumerable.Range(2, half.Length - 5).SelectMany(index => (int[]) [index, index + 1, last - index - 1, index, last - index - 1, last - index]);
        int[] front = [..flange, ..flange.Select(index => (index + half.Length) % count), ..web];
        var back = front.Reverse().Select(index => index + count);
        var sides = Enumerable.Range(0, count).SelectMany(index =>
        {
            var next = (index + 1) % count;

            return (int[]) [index, index + count, next + count, index, next + count, next];
        });

        int[] quarterCorners = [0, 1, 2, quarter.Length - 1];
        int[] halfCorners = [..quarterCorners, ..quarterCorners.Select(index => half.Length - 1 - index)];
        int[] corners = [..halfCorners, ..halfCorners.Select(index => index + half.Length)];

        return Create(ShapeKind.Solid, [..profile.Select(static point => (point.X, 0d, point.Z)), ..profile.Select(static point => (point.X, length, point.Z))], unitMillimeters: 1) with
        {
            Triangles = [..front, ..back, ..sides],
            Lines =
            [
                [..Enumerable.Range(0, count), 0],
                [..Enumerable.Range(count, count), count],
                ..corners.Select(index => (int[]) [index, index + count])
            ]
        };
    }

    private static ShapePreview Create(ShapeKind kind, IEnumerable<(double X, double Y, double Z)> points, double unitMillimeters = 1000)
    {
        return new ShapePreview
        {
            ShapeKind = kind,
            DocumentId = string.Empty,
            Path = string.Empty,
            Points = points.Select(point => new ShapePoint { XMillimeters = point.X * unitMillimeters, YMillimeters = point.Y * unitMillimeters, ZMillimeters = point.Z * unitMillimeters }).ToArray()
        };
    }
}

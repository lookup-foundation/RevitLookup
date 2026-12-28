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

using Avalonia;
using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Changes the figures of a geometry by the sizes of its look.
/// </summary>
internal static class ShapeSizing
{
    /// <summary>
    ///     Creates the figures with the sizes.
    /// </summary>
    /// <param name="elements">The figures in millimeters. The planes of a point have a half side of 1.</param>
    /// <param name="style">The look with the sizes.</param>
    /// <returns>The figures with the sizes. An extrusion adds lines only at the border of the surface.</returns>
    public static ShapeElement[] Apply(IReadOnlyList<ShapeElement> elements, ShapeStyle style)
    {
        var sizedElements = elements;

        if (style.ExtrusionMillimeters is > 0 and var extrusion)
        {
            sizedElements = [.. Extrude(sizedElements, extrusion)];
        }

        if (style.ScalePercent is { } scale)
        {
            sizedElements = [.. Scale(sizedElements, scale / 100d)];
        }

        return [.. sizedElements.Select(ApplyLength)];

        ShapeElement ApplyLength(ShapeElement element)
        {
            return element switch
            {
                ShapeTube tube => tube with { Diameter = style.DiameterMillimeters },
                ShapeSurface { Part: ShapePart.Planes } plane when style.AxisLengthMillimeters is { } length => plane with { Corners = Array.ConvertAll(plane.Corners, corner => corner * length) },
                ShapeAxis axis when style.AxisLengthMillimeters is { } length => axis with { End = axis.End * length },
                _ => element
            };
        }
    }

    // The surface moves along its normals, and lines connect its border with the border of the geometry
    private static IEnumerable<ShapeElement> Extrude(IReadOnlyList<ShapeElement> elements, double distance)
    {
        var corners = elements.OfType<ShapeSurface>().SelectMany(static surface => surface.Corners).ToArray();
        var normals = GetNormals(corners);
        var border = GetBorder(corners);

        foreach (var element in elements)
        {
            yield return element switch
            {
                ShapeSurface surface => surface with { Corners = Array.ConvertAll(surface.Corners, Move) },
                ShapeTriangles triangles => triangles with { Corners = Array.ConvertAll(triangles.Corners, Move) },
                ShapeNormal normal => normal with { Origin = normal.Origin + normal.Direction * distance },
                _ => element
            };
        }

        yield return new ShapeEdges(ShapePart.Mesh, [.. border, .. border.Select(side => new[] { side[0], Move(side[0]) })]);

        Vector3D Move(Vector3D corner) => corner + normals[corner] * distance;
    }

    private static Dictionary<Vector3D, Vector3D> GetNormals(Vector3D[] corners)
    {
        var normals = new Dictionary<Vector3D, Vector3D>();

        for (var index = 0; index < corners.Length; index += 3)
        {
            var normal = (corners[index + 1] - corners[index]).Cross(corners[index + 2] - corners[index]);

            foreach (var corner in corners.AsSpan(index, 3))
            {
                normals[corner] = normals.GetValueOrDefault(corner) + normal;
            }
        }

        return normals.ToDictionary(static pair => pair.Key, static pair => Vector3D.Normalize(pair.Value));
    }

    // Two triangles have a common side in opposite directions, and a side of the border belongs to one triangle
    private static Vector3D[][] GetBorder(Vector3D[] corners)
    {
        var sides = new HashSet<(Vector3D Start, Vector3D End)>();

        for (var index = 0; index < corners.Length; index++)
        {
            sides.Add((corners[index], corners[index % 3 == 2 ? index - 2 : index + 1]));
        }

        return [.. sides.Where(side => !sides.Contains((side.End, side.Start))).Select(static side => new[] { side.Start, side.End })];
    }

    private static IEnumerable<ShapeElement> Scale(IReadOnlyList<ShapeElement> elements, double factor)
    {
        var corners = elements.OfType<ShapeSurface>().SelectMany(static surface => surface.Corners).ToArray();
        var min = corners.Aggregate(static (first, second) => new Vector3D(Math.Min(first.X, second.X), Math.Min(first.Y, second.Y), Math.Min(first.Z, second.Z)));
        var max = corners.Aggregate(static (first, second) => new Vector3D(Math.Max(first.X, second.X), Math.Max(first.Y, second.Y), Math.Max(first.Z, second.Z)));
        var center = (min + max) * 0.5;

        return elements.Select(element => element switch
        {
            ShapeSurface surface => surface with { Corners = Array.ConvertAll(surface.Corners, Move) },
            ShapeEdges edges => edges with { Lines = [.. edges.Lines.Select(line => Array.ConvertAll(line, Move))] },
            _ => element
        });

        Vector3D Move(Vector3D corner) => center + (corner - center) * factor;
    }
}

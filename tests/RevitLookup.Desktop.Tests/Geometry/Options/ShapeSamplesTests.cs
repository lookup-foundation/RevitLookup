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

using System.Numerics;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Geometry.Options;

namespace RevitLookup.Desktop.Tests.Geometry.Options;

internal sealed class ShapeSamplesTests
{
    [Test]
    public async Task Solid_Triangles_FormClosedBodyWithOutwardNormals()
    {
        // Arrange
        const double profileArea = 5324;
        const double length = 150;
        var solid = ShapeSamples.Solid;

        // Act
        var sides = solid.Triangles.Chunk(3).SelectMany(static triangle => new[] { (triangle[0], triangle[1]), (triangle[1], triangle[2]), (triangle[2], triangle[0]) }).ToArray();
        var volume = solid.Triangles.Chunk(3).Sum(triangle => GetSignedVolume(solid.Points[triangle[0]], solid.Points[triangle[1]], solid.Points[triangle[2]]));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(sides).HasDistinctItems().Because("two triangles with one orientation have their common side in opposite directions");
            await Assert.That(sides.Select(static side => (side.Item2, side.Item1)).Except(sides)).IsEmpty().Because("each side belongs to two triangles");
            await Assert.That(volume).IsEqualTo(profileArea * length).Within(0.002 * profileArea * length).Because("EN 10365 specifies an area of 53.24 cm² for the profile HE 100 M");
        }
    }

    [Test]
    public async Task Solid_Lines_LieOnSidesOfTriangles()
    {
        // Arrange
        var solid = ShapeSamples.Solid;
        var sides = solid.Triangles.Chunk(3).SelectMany(static triangle => new[] { (triangle[0], triangle[1]), (triangle[1], triangle[2]), (triangle[2], triangle[0]) }).ToHashSet();

        // Act
        var segments = solid.Lines.SelectMany(static line => line.Zip(line.Skip(1)));

        // Assert
        await Assert.That(segments).All(segment => sides.Contains(segment) || sides.Contains((segment.Second, segment.First)));
    }

    [Test]
    public async Task Mesh_Terrain_HasUpwardTriangles()
    {
        // Arrange
        var mesh = ShapeSamples.Mesh;

        // Act
        var upwardAreas = mesh.Triangles.Chunk(3).Select(triangle => (First: mesh.Points[triangle[0]], Second: mesh.Points[triangle[1]], Third: mesh.Points[triangle[2]]))
            .Select(static corners => (corners.Second.XMillimeters - corners.First.XMillimeters) * (corners.Third.YMillimeters - corners.First.YMillimeters) - (corners.Second.YMillimeters - corners.First.YMillimeters) * (corners.Third.XMillimeters - corners.First.XMillimeters))
            .ToArray();

        // Assert
        await Assert.That(upwardAreas).Count().IsEqualTo(200);
        await Assert.That(upwardAreas).All(static area => area > 0);
    }

    [Test]
    public async Task Mesh_EachExtrusion_HasNoFoldedTriangle()
    {
        // Arrange
        var triangles = ShapeSamples.Mesh.Triangles.Chunk(3).ToArray();
        var corners = ShapeSamples.Mesh.Points.Select(static point => new Vector3((float)point.XMillimeters, (float)point.YMillimeters, (float)point.ZMillimeters)).ToArray();
        var normals = triangles.Select(triangle => GetNormal(corners, triangle)).ToArray();

        // The picture moves a corner along the sum of the normals of its triangles
        var directions = corners.Index().Select(corner => Vector3.Normalize(triangles.Zip(normals).Where(pair => pair.First.Contains(corner.Index)).Aggregate(Vector3.Zero, static (sum, pair) => sum + pair.Second))).ToArray();
        var extrusions = Enumerable.Range(0, (int)((SizeDefinition.Extrusion.Maximum - SizeDefinition.Extrusion.Minimum) / SizeDefinition.Extrusion.Step) + 1).Select(static step => SizeDefinition.Extrusion.Minimum + step * SizeDefinition.Extrusion.Step);

        // Act
        var foldedCounts = extrusions.ToDictionary(static extrusion => extrusion, extrusion =>
        {
            var movedCorners = corners.Zip(directions, (corner, direction) => corner + direction * (float)extrusion).ToArray();

            return triangles.Zip(normals).Count(pair => Vector3.Dot(GetNormal(movedCorners, pair.First), pair.Second) <= 0);
        });

        // Assert
        await Assert.That(foldedCounts.Keys).Contains(SizeDefinition.Extrusion.Maximum);
        await Assert.That(foldedCounts.Where(static folded => folded.Value > 0)).IsEmpty();
    }

    private static Vector3 GetNormal(Vector3[] corners, int[] triangle)
    {
        return Vector3.Cross(corners[triangle[1]] - corners[triangle[0]], corners[triangle[2]] - corners[triangle[0]]);
    }

    // The sum over a closed body with outward normals is its volume
    private static double GetSignedVolume(ShapePoint first, ShapePoint second, ShapePoint third)
    {
        return (first.XMillimeters * (second.YMillimeters * third.ZMillimeters - second.ZMillimeters * third.YMillimeters)
                + first.YMillimeters * (second.ZMillimeters * third.XMillimeters - second.XMillimeters * third.ZMillimeters)
                + first.ZMillimeters * (second.XMillimeters * third.YMillimeters - second.YMillimeters * third.XMillimeters)) / 6;
    }
}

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

namespace RevitLookup.Backend.Tests.Geometry.Shapes;

internal sealed class TubeTests
{
    [Test]
    [Arguments(0.01, 6)]
    [Arguments(0.25, 19)]
    [Arguments(1, 33)]
    public async Task CreateSurface_EachDiameter_SurroundsLine(double diameter, int sideCount)
    {
        // Arrange
        var radius = diameter / 2;
        var tube = new Tube([ModelVector.Zero, new ModelVector(3, 0, 0), new ModelVector(5, 0, 0)], diameter);

        // Act
        var surface = tube.CreateSurface();

        // Assert
        var sideWidth = 2 * radius * Math.Sin(Math.PI / sideCount);

        using (Assert.Multiple())
        {
            await Assert.That(surface.ComputeArea()).IsEqualTo(sideCount * sideWidth * 5).Within(ModelVector.Tolerance);
            await Assert.That(surface.Vertices.All(vertex => Math.Abs((vertex with { X = 0 }).Length - radius) < ModelVector.Tolerance)).IsTrue();
        }
    }

    [Test]
    public async Task CreateLines_TwoPoints_DrawsEachSide()
    {
        // Arrange
        const int sideCount = 33;
        var tube = new Tube([ModelVector.Zero, new ModelVector(0, 0, 5)], diameter: 1);

        // Act
        var lines = tube.CreateLines().GetLines();

        // Assert
        var sideWidth = Math.Sin(Math.PI / sideCount);
        await Assert.That(lines.Sum(static line => (line.End - line.Start).Length)).IsEqualTo(sideCount * (2 * 5 + 2 * sideWidth)).Within(1e-6);
    }

    [Test]
    public async Task CreateSurface_Corner_DividesAngle()
    {
        // Arrange
        var corner = new ModelVector(4, 0, 0);
        var tube = new Tube([ModelVector.Zero, corner, new ModelVector(4, 4, 0)], diameter: 0.5);

        // Act
        var surface = tube.CreateSurface();

        // Assert
        var ringSize = surface.Vertices.Length / 3;
        var ring = surface.Vertices.Skip(ringSize).Take(ringSize).Select(vertex => vertex - corner);

        await Assert.That(ring.All(static direction => Math.Abs(direction.X + direction.Y) < ModelVector.Tolerance)).IsTrue().Because("the ring at the corner is perpendicular to the direction between the neighboring points");
    }
}

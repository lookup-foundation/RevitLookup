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

using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Tests.Model.Geometry;

internal sealed class PlanRegionTests
{
    private const double Tolerance = 1e-9;

    [Test]
    public async Task Area_RectangleWithOpening_ExcludesOpening()
    {
        // Act
        var region = PlanRegion.CreateRectangle(5, 4).Cut(new PlanPoint(1, 1), width: 2, depth: 1);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(region.Area).IsEqualTo(18).Within(Tolerance);
            await Assert.That(region.Perimeter).IsEqualTo(24).Within(Tolerance);
        }
    }

    [Test]
    public async Task Area_Circle_FollowsFromRadius()
    {
        // Act
        var region = PlanRegion.CreateCircle(2);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(region.Area).IsEqualTo(Math.PI).Within(Tolerance);
            await Assert.That(region.Perimeter).IsEqualTo(Math.Tau).Within(Tolerance);
        }
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    public async Task Move_EachTurn_PreservesSizes(int quarterTurns)
    {
        // Arrange
        var region = new PlanRegion(
        [
            new PlanLine(new PlanPoint(0, 0), new PlanPoint(3, 0)),
            new PlanArc(new PlanPoint(3, 1), Radius: 1, StartAngle: -Math.PI / 2, SweepAngle: Math.PI),
            new PlanLine(new PlanPoint(3, 2), new PlanPoint(0, 2)),
            new PlanLine(new PlanPoint(0, 2), new PlanPoint(0, 0))
        ]);

        // Act
        var movedRegion = region.Move(new PlanMotion(quarterTurns * PlanMotion.QuarterTurn, X: 7, Y: -5));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(movedRegion.Area).IsEqualTo(6 + Math.PI / 2).Within(Tolerance);
            await Assert.That(movedRegion.Perimeter).IsEqualTo(8 + Math.PI).Within(Tolerance);
            await Assert.That(GetTriangleArea(movedRegion)).IsEqualTo(GetTriangleArea(region)).Within(Tolerance);
        }
    }

    [Test]
    public async Task Triangulate_ConcaveOutlineWithOpening_CoversArea()
    {
        // Arrange
        var region = PlanRegion
            .CreatePolygon(new PlanPoint(0, 0), new PlanPoint(6, 0), new PlanPoint(6, 5), new PlanPoint(4, 5), new PlanPoint(4, 3), new PlanPoint(2, 3), new PlanPoint(2, 5), new PlanPoint(0, 5))
            .Cut(new PlanPoint(1, 1), width: 4, depth: 1);

        // Assert
        await Assert.That(GetTriangleArea(region)).IsEqualTo(22).Within(Tolerance);
    }

    private static double GetTriangleArea(PlanRegion region)
    {
        return region.Triangulate().Chunk(3).Sum(static triangle => ((triangle[1].X - triangle[0].X) * (triangle[2].Y - triangle[0].Y) - (triangle[2].X - triangle[0].X) * (triangle[1].Y - triangle[0].Y)) / 2);
    }
}

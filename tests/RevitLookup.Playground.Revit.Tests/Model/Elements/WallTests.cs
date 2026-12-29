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

using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.RevitApi;

namespace RevitLookup.Playground.Revit.Tests.Model.Elements;

internal sealed class WallTests
{
    private const double Tolerance = 1e-6;

    private readonly SampleDocument _document = new SampleSession(2027, ModelSize.Medium, new ApiCatalog(2027)).Document!;

    [Test]
    public async Task Walls_EachPairOfNeighbors_HasDifferentLayers()
    {
        // Act
        var layers = _document.Walls.Where(static wall => wall.StackedOwner is null).Select(DescribeLayers).ToArray();

        // Assert
        await Assert.That(layers.Zip(layers.Skip(1)).Where(static pair => pair.First == pair.Second)).IsEmpty();
    }

    [Test]
    public async Task WallTypes_EachType_HasUniqueNameAndFewWalls()
    {
        // Arrange
        var constructions = WallConstructions.All;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(constructions.Select(static construction => construction.Name)).HasDistinctItems();
            await Assert.That(constructions.Select(static construction => string.Join(';', construction.Layers)).Distinct().Count()).IsGreaterThan(80);
            await Assert.That(_document.Walls.GroupBy(static wall => wall.Name).Max(static walls => walls.Count())).IsLessThan(10);
        }
    }

    [Test]
    public async Task Width_EachWallWithLayers_IsSumOfLayers()
    {
        // Act
        var widths = _document.Walls
            .Where(static wall => wall.Construction.Layers.Count > 0)
            .Select(static wall => (
                Member: DisplayUnit.Millimeters.FromInternal((double)wall.FindValue("Width")!.Value.Value!),
                Parameter: DisplayUnit.Millimeters.FromInternal(((SampleQuantity)wall.ElementType!.Parameters.Single(static parameter => parameter.BuiltInParameter == "WALL_ATTR_WIDTH_PARAM").Value.Value!).InternalValue),
                Layers: wall.Construction.Layers.Sum(static layer => layer.WidthMillimeters)))
            .ToArray();

        // Assert
        await Assert.That(widths.Where(static width => Math.Abs(width.Member - width.Layers) > Tolerance || Math.Abs(width.Parameter - width.Layers) > Tolerance)).IsEmpty();
    }

    [Test]
    public async Task Parameters_AngleFromVertical_ExistsOnlyForInclinedWalls()
    {
        // Act
        var angles = _document.Walls
            .Select(static wall => (
                CrossSection: ((InspectedValue)wall.FindValue("CrossSection")!.Value.Value!).Text,
                Parameter: wall.Parameters.SingleOrDefault(static parameter => parameter.BuiltInParameter == "WALL_SINGLE_SLANT_ANGLE_FROM_VERTICAL")?.Value.Value,
                Slope: wall.SlantAngle))
            .ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(angles.Where(static angle => angle.CrossSection == "SingleSlanted")).IsNotEmpty().And.ContainsOnly(static angle => angle.Parameter is SampleQuantity { Kind: QuantityKind.Angle } parameter && Math.Abs(parameter.InternalValue - angle.Slope) < Tolerance);
            await Assert.That(angles.Where(static angle => angle.CrossSection == "Vertical")).ContainsOnly(static angle => angle.Parameter is null);
        }
    }

    [Test]
    public async Task Orientation_StraightWalls_IsUnitVectorAtExteriorSide()
    {
        // Act
        var walls = _document.Walls.Where(static wall => wall.Geometry!.Axis!.Circle is null).ToArray();
        var orientations = walls.Select(GetOrientation).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(orientations.Where(static orientation => Math.Abs(double.Hypot(orientation.X, orientation.Y) - 1) > Tolerance || orientation.Z != 0)).IsEmpty();
            await Assert.That(orientations.Where(static orientation => Math.Abs(orientation.X) > Tolerance && Math.Abs(orientation.Y) > Tolerance)).IsNotEmpty().Because("a part of the walls has an angle to the axes");
            await Assert.That(walls.Where(static wall => !IsAtExteriorSide(wall))).IsEmpty();
        }

        static bool IsAtExteriorSide(SampleWall wall)
        {
            var axis = wall.Geometry!.Axis!;
            var direction = (axis.End - axis.Start).Normalize();
            var orientation = GetOrientation(wall);
            // The exterior side is at the left of the location line, and a flip exchanges the sides
            var sign = wall.FindValue("Flipped")!.Value.Value is true ? -1 : 1;

            return Math.Abs(orientation.X + sign * direction.Y) < Tolerance && Math.Abs(orientation.Y - sign * direction.X) < Tolerance;
        }
    }

    [Test]
    public async Task Parameters_PlaceOfWall_AgreesWithMembersAndGeometry()
    {
        // Assert
        using (Assert.Multiple())
        {
            await AssertSameLengthsAsync("CURVE_ELEM_LENGTH", static wall => wall.Geometry!.Axis!.Length);
            await AssertSameLengthsAsync("WALL_USER_HEIGHT_PARAM", static wall => wall.Geometry!.Box.Size.Z);
            await AssertSameLengthsAsync("WALL_BASE_OFFSET", static wall => wall.Geometry!.Box.Minimum.Z - wall.Level!.ElevationMeters);
            await Assert.That(_document.Walls.Where(static wall => wall.FindValue("LevelId") is not { Value: SampleElement level } || level.Name != wall.Level!.Name)).IsEmpty();
        }

        async Task AssertSameLengthsAsync(string parameterName, Func<SampleWall, double> getLength)
        {
            await Assert.That(_document.Walls.Where(wall => Math.Abs(DisplayUnit.Millimeters.FromInternal(((SampleQuantity)GetParameter(wall, parameterName).Value.Value!).InternalValue) / 1000 - getLength(wall)) > Tolerance)).IsEmpty().Because(parameterName);
        }
    }

    [Test]
    [Arguments("Doors")]
    [Arguments("Windows")]
    [Arguments("Curtain Panels")]
    public async Task Geometry_ElementInWall_FollowsAngleOfWall(string category)
    {
        // Act
        var instances = _document.GetElements(category).OfType<SampleFamilyInstance>().Where(static instance => instance.FindHost() is not null).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(instances.Where(static instance => GetSlope(instance.FindHost()!) > Tolerance)).IsNotEmpty();
            await Assert.That(instances.Where(static instance => !IsInside(instance.FindHost()!, instance.Geometry!.Solid!))).IsEmpty();
        }

        static double GetSlope(SampleWall wall) => Math.Min(Math.Abs(GetOrientation(wall).X), Math.Abs(GetOrientation(wall).Y));

        static bool IsInside(SampleWall wall, SampleSolid solid)
        {
            var axis = wall.Geometry!.Axis!;
            var direction = (axis.End - axis.Start).Normalize();
            var halfThickness = WallLayout.GetThickness(wall) / 2;

            return solid.Edges.SelectMany(static edge => edge.Points).Select(point => point - axis.Start).All(point =>
                point.X * direction.X + point.Y * direction.Y is var distance
                && distance > -Tolerance
                && distance < axis.Length + Tolerance
                && Math.Abs(point.X * direction.Y - point.Y * direction.X) < halfThickness + Tolerance);
        }
    }

    [Test]
    public async Task FindInserts_EachWall_ReturnsOpeningsWithoutOverlap()
    {
        // Act
        var openings = _document.Walls
            .Select(static wall => ((SampleCollection)wall.FindValue("FindInserts")!.Value.Value!).GetItems().Cast<SampleFamilyInstance>().Select(opening => (Center: wall.Geometry!.Axis!.GetDistance(opening.Geometry!.Position!.Value), OpeningLayout.GetSize(opening.Name).Width)).OrderBy(static opening => opening.Center).ToArray())
            .ToArray();
        var neighbors = openings.SelectMany(static wall => wall.Zip(wall.Skip(1))).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(neighbors).IsNotEmpty();
            await Assert.That(neighbors.Where(static pair => pair.Second.Center - pair.First.Center < (pair.First.Width + pair.Second.Width) / 2)).IsEmpty();
        }
    }

    [Test]
    public async Task GetStackedWallMemberIds_StackedWall_ReturnsWallsAboveEachOther()
    {
        // Act
        var stackedWalls = _document.Walls.Where(static wall => wall.FindValue("IsStackedWall") is { Value: true }).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(stackedWalls).IsNotEmpty();
            foreach (var wall in stackedWalls)
            {
                var members = ((SampleCollection)wall.FindValue("GetStackedWallMemberIds")!.Value.Value!).GetItems().Cast<SampleWall>().OrderBy(static member => member.BaseMeters).ToArray();

                await Assert.That(members.Select(static member => member.StackedOwner!)).IsEquivalentTo([wall, wall]);
                await Assert.That((members[0].BaseMeters, members[^1].TopMeters)).IsEqualTo((wall.BaseMeters, wall.TopMeters));
                await Assert.That(members[0].TopMeters).IsEqualTo(members[^1].BaseMeters);
            }
        }
    }

    private static string DescribeLayers(SampleWall wall)
    {
        return $"{wall.Construction.Kind}: {string.Join(';', wall.Construction.Layers)}";
    }

    private static VectorValue GetOrientation(SampleWall wall)
    {
        return (VectorValue)wall.FindValue("Orientation")!.Value.Value!;
    }

    private static SampleParameter GetParameter(SampleWall wall, string builtInParameter)
    {
        return wall.Parameters.Single(parameter => parameter.BuiltInParameter == builtInParameter);
    }
}

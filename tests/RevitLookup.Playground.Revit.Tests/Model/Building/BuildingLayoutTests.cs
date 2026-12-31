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

using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.Mechanical;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Descriptors.Previews;
using RevitLookup.Inspection.Previews;
using RevitLookup.Inspection.Values;
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Model.Units;
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace RevitLookup.Playground.Revit.Tests.Model.Building;

[Arguments(1)]
[Arguments(2)]
internal sealed class BuildingLayoutTests(int projectNumber)
{
    /// <summary>
    ///     The difference in meters and square meters that the sums of the coordinates cause.
    /// </summary>
    private const double Tolerance = 1e-6;

    private readonly SampleDocument _document = new SampleSession(2027).OpenDocument(SampleProject.Create(ModelSize.Medium, projectNumber));

    [Test]
    [Arguments("Walls", 15)]
    [Arguments("Rooms", 15)]
    [Arguments("Floors", 15)]
    [Arguments("Ducts", 15)]
    [Arguments("Curtain Panels", 10)]
    [Arguments("Doors", 3)]
    [Arguments("Windows", 3)]
    [Arguments("Structural Columns", 3)]
    [Arguments("Structural Framing", 5)]
    [Arguments("Furniture", 3)]
    [Arguments("Casework", 5)]
    [Arguments("Plumbing Fixtures", 3)]
    public async Task CreateGeometry_FirstElements_HaveDifferentSizes(string category, int expectedCount)
    {
        // Act
        var solids = _document.GetElements(category).Take(20).Select(static element => element.Geometry!.Solid!);

        // Assert
        await Assert.That(solids.Select(static solid => (Math.Round(solid.Section.Area, 6), Math.Round(solid.Length, 6))).Distinct().Count()).IsGreaterThanOrEqualTo(expectedCount);
    }

    [Test]
    [Arguments("Rooms", new[] { 4, 6, 8 })]
    [Arguments("Floors", new[] { 4, 6, 8 })]
    public async Task CreateGeometry_RoomsAndFloors_HaveDifferentOutlines(string category, int[] expectedCurveCounts)
    {
        // Act
        var sections = _document.GetElements(category).Select(static element => element.Geometry!.Solid!.Section).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(sections.Select(static section => section.Outline.Count).Distinct()).IsEquivalentTo(expectedCurveCounts);
            await Assert.That(sections.Any(static section => section.Openings.Count > 0)).IsEqualTo(category == "Floors");
            await Assert.That(sections.Any(static section => section.Outline.Any(static curve => curve is PlanArc))).IsEqualTo(category == "Floors");
        }
    }

    [Test]
    public async Task CreateGeometry_EachSolid_TrianglesHaveAreaOfFaces()
    {
        // Act
        var differences = _document.Elements
            .Where(static element => element.Geometry?.Solid is not null)
            .SelectMany(static element => element.Geometry!.Solid!.Faces.Where(static face => face.Circle is null).Select(face => (element.Title, face.Name, Difference: Math.Abs(GetArea(face) - face.Area))))
            // The lines of a drawing cut the segments of an arc off a flat end
            .Where(static face => face.Difference > Tolerance && face.Name is not ("Top" or "Bottom"));

        // Assert
        await Assert.That(differences).IsEmpty();
    }

    [Test]
    public async Task CreateGeometry_FlatFaces_TrianglesLookInDirectionOfNormal()
    {
        // Act
        var faces = _document.Elements
            .Where(static element => element.Geometry?.Solid is not null)
            .SelectMany(static element => element.Geometry!.Solid!.Faces.Where(static face => face.Circle is null).Select(face => (element.Title, Face: face)))
            .Where(static item => item.Face.Triangles.Chunk(3).Any(triangle => GetLength((triangle[1] - triangle[0]).Cross(triangle[2] - triangle[0]).Normalize() - item.Face.Normal) > Tolerance))
            .Select(static item => (item.Title, item.Face.Name));

        // Assert
        await Assert.That(faces).IsEmpty();
    }

    [Test]
    public async Task CreateGeometry_FlatSections_TrianglesHaveAreaOfSection()
    {
        // Act
        var differences = _document.Elements
            .Select(static element => element.Geometry?.Solid)
            .OfType<SampleSolid>()
            .Where(static solid => solid.Section.Loops.All(static loop => loop.All(static curve => curve is PlanLine)))
            .Where(static solid => Math.Abs(GetArea(solid.EndFace) - solid.Section.Area) > Tolerance || Math.Abs(GetArea(solid.StartFace) - solid.Section.Area) > Tolerance);

        // Assert
        await Assert.That(differences).IsEmpty();
    }

    [Test]
    public async Task CreateGeometry_RoomsAndFloors_AreInsideBuilding()
    {
        // Act
        var boxes = _document.GetElements("Rooms").Concat(_document.GetElements("Floors")).Select(static element => element.Geometry!.Box);

        // Assert
        await Assert.That(boxes.Where(static box => box.Minimum.X < -Tolerance || box.Minimum.Y < -Tolerance || box.Maximum.X > BuildingLayout.Width + Tolerance || box.Maximum.Y > BuildingLayout.Depth + Tolerance)).IsEmpty();
    }

    [Test]
    [Arguments("Doors")]
    [Arguments("Windows")]
    public async Task CreateGeometry_Openings_AreInsideTheirWalls(string category)
    {
        // Arrange
        var openings = _document.GetElements(category).OfType<SampleFamilyInstance>().Where(static opening => opening.Name != OpeningLayout.SkylightType).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(openings.Where(static opening => opening.FindHost() is null)).IsEmpty();
            await Assert.That(openings.Where(static opening => opening.FindHost()!.Level != opening.Level)).IsEmpty();
            await Assert.That(openings.Where(static opening => !Contains(opening.FindHost()!.Geometry!.Box, opening.Geometry!.Box))).IsEmpty();
        }

        static bool Contains(ElementBox wall, ElementBox opening)
        {
            return opening.Minimum.X >= wall.Minimum.X - Tolerance && opening.Minimum.Y >= wall.Minimum.Y - Tolerance && opening.Maximum.X <= wall.Maximum.X + Tolerance && opening.Maximum.Y <= wall.Maximum.Y + Tolerance;
        }
    }

    [Test]
    public async Task CreateGeometry_Walls_SideFacesFollowOrientation()
    {
        // Act
        var walls = _document.Walls.Where(static wall => wall.Geometry!.Axis!.Circle is null);

        // Assert
        await Assert.That(walls.Where(static wall => !IsSameDirection(((Wall)wall.Object).Orientation, wall.Geometry!.Solid!.SideFaces[0].Normal))).IsEmpty();

        static bool IsSameDirection(XYZ orientation, SpacePoint normal)
        {
            // The faces of an inclined wall have an inclined normal
            var direction = (normal with { Z = 0 }).Normalize();

            return Math.Abs(orientation.X - direction.X) < Tolerance && Math.Abs(orientation.Y - direction.Y) < Tolerance;
        }
    }

    [Test]
    [Arguments("Rooms", BuiltInParameter.ROOM_AREA, "Area")]
    [Arguments("Rooms", BuiltInParameter.ROOM_PERIMETER, "Perimeter")]
    [Arguments("Rooms", BuiltInParameter.ROOM_VOLUME, "Volume")]
    [Arguments("Rooms", BuiltInParameter.ROOM_HEIGHT, "UnboundedHeight")]
    [Arguments("Ducts", BuiltInParameter.RBS_CURVE_WIDTH_PARAM, "Width")]
    [Arguments("Ducts", BuiltInParameter.RBS_CURVE_HEIGHT_PARAM, "Height")]
    [Arguments("Ducts", BuiltInParameter.RBS_CURVE_DIAMETER_PARAM, "Diameter")]
    public async Task Parameters_SizeOfElement_EqualsMember(string category, BuiltInParameter identifier, string memberName)
    {
        // Act
        var sizes = _document.GetElements(category)
            .Select(element => (Parameter: element.Object.get_Parameter(identifier), element.Object))
            .Where(static size => size.Parameter is not null)
            .Select(size => (Parameter: size.Parameter!.AsDouble(), Member: size.Object.GetType().GetProperty(memberName)!.GetValue(size.Object)))
            .ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(sizes).IsNotEmpty();
            await Assert.That(sizes.Where(static size => !size.Parameter.Equals(size.Member))).IsEmpty();
        }
    }

    [Test]
    [Arguments("Doors")]
    [Arguments("Windows")]
    public async Task HostParameter_EachOpening_IsPlaceOnWall(string category)
    {
        // Act
        var places = _document.GetElements(category).OfType<SampleFamilyInstance>()
            .Where(static opening => opening.FindHost() is not null)
            .Select(static opening => (Actual: SampleUnit.Millimeters.FromInternal(((FamilyInstance)opening.Object).HostParameter) / 1000, Expected: GetPlace(opening.FindHost()!.Geometry!.Axis!, opening.Geometry!.Position!.Value)));

        // Assert
        await Assert.That(places.Where(static place => Math.Abs(place.Actual - place.Expected) > Tolerance)).IsEmpty();

        static double GetPlace(SpaceCurve axis, SpacePoint position)
        {
            return GetLength(position with { Z = axis.Start.Z } - axis.Start);
        }
    }

    [Test]
    public async Task XDirection_Arc_LeadsFromCenterToStart()
    {
        // Arrange
        var axis = _document.Walls.Select(static wall => wall.Geometry!.Axis!).First(static axis => axis.Circle is not null);
        var circle = axis.Circle!;

        // Act
        var arc = (Arc)Curve.Create(axis, element: null);
        var xDirection = GetDirection(arc.XDirection);
        var yDirection = GetDirection(arc.YDirection);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetLength(circle.Center + xDirection * circle.Radius - axis.Start)).IsLessThan(Tolerance);
            await Assert.That(GetLength(xDirection.Cross(yDirection) - circle.Normal)).IsLessThan(Tolerance);
        }

        static SpacePoint GetDirection(XYZ vector) => new(vector.X, vector.Y, vector.Z);
    }

    [Test]
    public async Task GetDefaultLocation_EachRoom_IsInsideRoom()
    {
        // Act
        var rooms = _document.GetElements("Rooms").OfType<SampleRoom>().Select(static room => (Location: ((Room)room.Object).GetDefaultLocation(), room.Geometry!.Box, Position: room.Geometry.Position!.Value)).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rooms.Where(static room => !room.Location.IsAlmostEqualTo(SampleGeometry.CreatePoint(room.Position)))).IsEmpty();
            await Assert.That(rooms.Where(static room => room.Position.X <= room.Box.Minimum.X || room.Position.X >= room.Box.Maximum.X || room.Position.Y <= room.Box.Minimum.Y || room.Position.Y >= room.Box.Maximum.Y)).IsEmpty();
        }
    }

    [Test]
    public async Task CreatePreview_Room_HasAreaOfParameter()
    {
        // Arrange
        var converter = new QuantityConverter(_document.Object.GetUnits());

        // Act
        var rooms = _document.GetElements("Rooms").OfType<SampleRoom>().Select(room => (Drawing: GetArea((RoomBoundaryPreview)new BoundarySource((Room)room.Object).ToContract(_document.Object, "", "", converter)!), room.Solid.Section.Area));

        // Assert
        await Assert.That(rooms.Where(static room => Math.Abs(room.Drawing - room.Area) > Tolerance)).IsEmpty();
    }

    [Test]
    public async Task Width_RoundDuct_ThrowsException()
    {
        // Arrange
        var ducts = _document.GetElements("Ducts").OfType<SampleDuct>().ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(() => ((Duct)ducts.First(static duct => duct.IsRound).Object).Width).Throws<InvalidOperationException>();
            await Assert.That(() => ((Duct)ducts.First(static duct => !duct.IsRound).Object).Diameter).Throws<InvalidOperationException>();
        }
    }

    private static double GetArea(SolidFace face)
    {
        return face.Triangles.Chunk(3).Sum(static triangle => GetLength((triangle[1] - triangle[0]).Cross(triangle[2] - triangle[0])) / 2);
    }

    private static double GetLength(SpacePoint vector)
    {
        return Math.Sqrt(vector.X * vector.X + vector.Y * vector.Y + vector.Z * vector.Z);
    }

    private static double GetArea(RoomBoundaryPreview preview)
    {
        var points = preview.Loops.Single().Segments.Select(static segment => segment.Points[0]).ToArray();

        return points.Zip(points.Skip(1).Append(points[0]), static (start, end) => (start.XMillimeters * end.YMillimeters - end.XMillimeters * start.YMillimeters) / 2_000_000).Sum();
    }
}

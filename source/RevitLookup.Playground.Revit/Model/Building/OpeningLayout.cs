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

using Bogus;
using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Building;

/// <summary>
///     Places the doors and the windows in the walls.
/// </summary>
internal static class OpeningLayout
{
    /// <summary>
    ///     The name of the window type in a roof.
    /// </summary>
    public const string SkylightType = "Skylight 1180 x 1400";

    /// <summary>
    ///     The name of the door type in a curtain wall.
    /// </summary>
    public const string CurtainWallDoorType = "Curtain Wall Single Glass";

    /// <summary>
    ///     The smallest distance from an opening to the end of its wall and to the next opening in meters.
    /// </summary>
    public const double WallMargin = 0.1;

    private const double SkylightHeight = 0.1;

    /// <summary>
    ///     Returns the size of a type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The width and the height in meters.</returns>
    public static (double Width, double Height) GetSize(string typeName)
    {
        return typeName switch
        {
            "Single Flush 900 x 2100" => (0.9, 2.1),
            "Single Flush 800 x 2100" => (0.8, 2.1),
            "Double Glass 1800 x 2100" => (1.8, 2.1),
            // The door of 36 x 84 inches in the families of Revit
            CurtainWallDoorType => (0.915, 2.134),
            "Fixed 915 x 1220" => (0.915, 1.22),
            "Casement 610 x 1220" => (0.61, 1.22),
            SkylightType => (1.18, 1.4),
            _ => throw new ArgumentOutOfRangeException(nameof(typeName), typeName, message: null)
        };
    }

    /// <summary>
    ///     Determines whether a wall can contain an opening.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <param name="opening">The door or the window.</param>
    /// <returns><see langword="true" /> if the wall is straight and vertical, is on the level of the opening, and has a suitable type; otherwise, <see langword="false" />.</returns>
    public static bool CanContain(SampleWall wall, SampleFamilyInstance opening)
    {
        if (wall.Level != opening.Level)
        {
            return false;
        }

        var hasSuitableType = opening switch
        {
            { Category.Name: "Windows" } => wall is { IsExterior: true, Construction.Kind: ConstructionKind.Basic } && wall.Name.StartsWith("Exterior", StringComparison.Ordinal),
            { Name: CurtainWallDoorType } => wall.Construction.Kind is ConstructionKind.Curtain,
            _ => !wall.IsExterior
        };

        return hasSuitableType && wall is { IsArc: false, SlantAngle: 0, StackedOwner: null };
    }

    /// <summary>
    ///     Creates the geometry of a door or a window.
    /// </summary>
    /// <param name="opening">The door or the window.</param>
    /// <param name="random">The generator of the opening.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(SampleFamilyInstance opening, Randomizer random)
    {
        var (width, height) = GetSize(opening.Name);
        var elevation = opening.Level!.ElevationMeters;

        if (opening.Document.Openings.FindPart(opening) is not var (wall, start, freeLength))
        {
            var center = new PlanPoint(random.Length(width, BuildingLayout.Width - width), random.Length(height, BuildingLayout.Depth - height));

            return Create(center, angle: 0, width, height, elevation, SkylightHeight);
        }

        var axis = wall.Geometry!.Axis!;
        var place = axis.Start + (axis.End - axis.Start).Normalize() * Math.Round(start + width / 2 + random.Double(0, freeLength), 2);
        var bottom = elevation + (opening.Category.Name == "Doors" ? 0 : GetSill(random));

        return CreateInsert(wall, new PlanPoint(place.X, place.Y), width, bottom, height);
    }

    /// <summary>
    ///     Creates the geometry of an instance that has the thickness of its wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <param name="center">The center of the instance in the plan.</param>
    /// <param name="width">The width of the instance in meters.</param>
    /// <param name="bottom">The height of the bottom above the ground in meters.</param>
    /// <param name="height">The height of the instance in meters.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry CreateInsert(SampleWall wall, PlanPoint center, double width, double bottom, double height)
    {
        // The front of a family looks along its Y axis, and the exterior side of a wall looks against the Y axis
        return Create(center, wall.Geometry!.Angle + Math.PI, width, WallLayout.GetThickness(wall), bottom, height);
    }

    /// <summary>
    ///     Selects the height of a window above the level.
    /// </summary>
    /// <remarks>The smallest sill is <see href="https://up.codes/s/window-openings">36 inches</see>: the International Building Code limits the opening of a lower window in a dwelling.</remarks>
    private static double GetSill(Randomizer random)
    {
        return random.Int(92, 106) / 100d;
    }

    private static ElementGeometry Create(PlanPoint center, double angle, double width, double depth, double bottom, double height)
    {
        var frame = SolidFrame.CreateHorizontal(bottom);
        var region = PlanRegion.CreateRectangle(width, depth).Move(new PlanMotion(0, -width / 2, -depth / 2)).Move(new PlanMotion(angle, center.X, center.Y));

        return ElementGeometry.Create(new SampleSolid(region, frame, height)) with { Position = frame.Place(center), Angle = angle };
    }
}

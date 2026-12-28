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
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Model.Geometry;

namespace RevitLookup.Playground.Model.Building;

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
    ///     The distance from an opening to the end of its wall in meters.
    /// </summary>
    private const double WallMargin = 0.1;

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
            "Curtain Wall Single Glass" => (0.915, 2.134),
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
    /// <returns><see langword="true" /> if the wall is straight, is on the level of the opening, and has a suitable type; otherwise, <see langword="false" />.</returns>
    public static bool CanContain(SampleWall wall, SampleFamilyInstance opening)
    {
        var wallType = opening switch
        {
            { Category.Name: "Windows" } => "Exterior - Brick on CMU",
            { Name: "Curtain Wall Single Glass" } => "Curtain Wall Storefront",
            _ => "Interior"
        };

        return !WallLayout.IsArc(wall.Index) && wall.Name.StartsWith(wallType, StringComparison.Ordinal) && wall.Level == opening.Level;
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

        if (opening.FindHost()?.Geometry is not { } wall)
        {
            var corner = new PlanPoint(random.Length(0, BuildingLayout.Width - width), random.Length(0, BuildingLayout.Depth - height));

            return Create(corner, width, height, elevation, SkylightHeight, quarterTurns: 0);
        }

        var isAlongBuilding = wall.QuarterTurns % 2 == 0;
        var offset = random.Double(WallMargin, wall.Axis!.Length - width - WallMargin);
        var position = Math.Round(offset, 2);
        var bottom = elevation + (opening.Category.Name == "Doors" ? 0 : GetSill(random));

        return isAlongBuilding
            ? Create(new PlanPoint(wall.Box.Minimum.X + position, wall.Box.Minimum.Y), width, wall.Box.Size.Y, bottom, height, wall.QuarterTurns)
            : Create(new PlanPoint(wall.Box.Minimum.X, wall.Box.Minimum.Y + position), wall.Box.Size.X, width, bottom, height, wall.QuarterTurns);
    }

    /// <summary>
    ///     Selects the height of a window above the level.
    /// </summary>
    /// <remarks>The smallest sill is <see href="https://up.codes/s/window-openings">36 inches</see>: the International Building Code limits the opening of a lower window in a dwelling.</remarks>
    private static double GetSill(Randomizer random)
    {
        return random.Int(92, 106) / 100d;
    }

    private static ElementGeometry Create(PlanPoint corner, double width, double depth, double bottom, double height, int quarterTurns)
    {
        var frame = SolidFrame.CreateHorizontal(bottom);

        return ElementGeometry.Create(new SampleSolid(PlanRegion.CreateRectangle(width, depth).Move(new PlanMotion(0, corner.X, corner.Y)), frame, height)) with
        {
            Position = frame.Place(new PlanPoint(corner.X + width / 2, corner.Y + depth / 2)),
            QuarterTurns = quarterTurns
        };
    }
}

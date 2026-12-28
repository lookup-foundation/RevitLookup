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

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Places the elements in an office building of 42 x 24 m.
/// </summary>
internal static class BuildingLayout
{
    private const double Width = 42;
    private const double Depth = 24;
    private const double WallHeight = 3.2;

    /// <summary>
    ///     Gets the levels.
    /// </summary>
    public static IReadOnlyList<LevelLayout> Levels { get; } =
    [
        new("Level 1", 0),
        new("Level 2", 4),
        new("Level 3", 8),
        new("Level 4", 12),
        new("Level 5", 16),
        new("Roof", 20),
        new("Basement", -4),
        new("Parking", -8)
    ];

    /// <summary>
    ///     Selects the level of an element.
    /// </summary>
    /// <param name="category">The category of the element.</param>
    /// <param name="index">The index of the element in the category.</param>
    /// <returns>The index of the level.</returns>
    public static int GetLevelIndex(SampleCategory category, int index)
    {
        return category.Name switch
        {
            "Parking" => 7,
            "Planting" => 0,
            _ => (index % 11 % 6) switch
            {
                > 3 => 6,
                var level => level
            }
        };
    }

    /// <summary>
    ///     Computes the length of a wall.
    /// </summary>
    /// <param name="index">The index of the wall.</param>
    /// <param name="isExterior"><see langword="true" /> for a wall of the facade; otherwise, <see langword="false" />.</param>
    /// <returns>The length in millimeters.</returns>
    public static double GetWallLength(int index, bool isExterior)
    {
        var length = 890 + ((long)index * index * 37 + 66) % 211 * 85;
        var limit = isExterior ? 18_800 : index % 2 == 0 ? 11_000 : 8_000;

        return length <= limit ? length : 900 + length % (limit - 900);
    }

    /// <summary>
    ///     Places an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The box of the element, or <see langword="null" /> if the element has no geometry.</returns>
    public static Footprint? GetFootprint(SampleElement element)
    {
        var index = element.Index;
        var bottom = element.Level?.ElevationMeters ?? 0;
        var side = index % 4;
        var (first, second) = GetPosition(index);

        return element.Category.Name switch
        {
            _ when element is SampleElementType => null,
            "Walls" => GetWallFootprint((SampleWall)element, first, side, bottom),
            "Curtain Panels" => GetFacadeFootprint(1.45, 0.05, index % 28 / 27d, side, bottom + index / 112 % 2 * 1.6, 1.55),
            "Windows" => GetFacadeFootprint(0.915, 0.2, index % 14 / 13d, side, bottom + 0.9, 1.22),
            "Doors" when index % 2 == 0 => new Footprint(1.2 + 3 * (index / 2 % 13), index % 4 == 0 ? 8 : 16, 0.9, 0.15, bottom, 2.1),
            "Doors" => new Footprint(3 * (1 + index % 13), 2 + index % 3 * 7, 0.15, 0.9, bottom, 2.1),
            "Structural Columns" => new Footprint(6 * (index % 8), 6 * (index / 8 % 5), 0.45, 0.6, bottom, 4),
            "Structural Framing" when index % 2 == 0 => new Footprint(6 * (index / 2 % 7), 6 * (index / 14 % 5), 6, 0.3, bottom + 3.4, 0.6),
            "Structural Framing" => new Footprint(6 * (index / 2 % 8), 6 * (index / 16 % 4), 0.3, 6, bottom + 3.4, 0.6),
            "Rooms" => new Footprint(6 * (index % 7), index % 14 < 7 ? 0 : 16, 6, 8, bottom, 3),
            "Floors" => new Footprint(0, 0, Width, Depth, bottom - 0.2, 0.2),
            "Ducts" when index % 2 == 0 => new Footprint(Snap(first * 36), 10 + index % 6, 1.5 + second * 5, 0.5, bottom + 3, 0.35),
            "Ducts" => new Footprint(Snap(first * 40), 9 + Snap(second * 4), 0.4, 3, bottom + 3, 0.35),
            "Grids" when index < 8 => new Footprint(6 * index, -2, 0, Depth + 4, 0, 0),
            "Grids" => new Footprint(-2, 6 * (index - 8), Width + 4, 0, 0, 0),
            "Lighting Fixtures" => new Footprint(1.2 + 2.4 * (index % 17), 1.5 + 3 * (index / 17 % 8), 0.6, 0.6, bottom + 2.8, 0.1),
            "Parking" => new Footprint(2.7 * (index % 15), index / 15 % 2 == 0 ? 0.5 : 17.5, 2.7, 5.4, bottom, 0.05),
            "Planting" => new Footprint(-10 + first * 62, (index % 2 == 0 ? -9 : 27) + second * 6, 2.5, 2.5, bottom, 7),
            _ when element.Category.HasLevel => new Footprint(Snap(0.5 + first * (Width - 2)), Snap(0.5 + second * (Depth - 2)), 0.6, 0.6, bottom, 0.9),
            _ => null
        };
    }

    private static Footprint GetWallFootprint(SampleWall wall, double position, int side, double bottom)
    {
        var index = wall.Index;
        var length = wall.LengthMillimeters / 1000;
        var thickness = Math.Max(wall.WidthMillimeters, 60) / 1000;

        if (wall.IsExterior)
        {
            return GetFacadeFootprint(length, thickness, position, side, bottom, WallHeight);
        }

        return index % 2 == 0
            ? new Footprint(Snap(position * (Width - length)), (index / 4 % 5 + 1) * 4, length, thickness, bottom, WallHeight)
            : new Footprint(3 * (1 + index / 4 % 13), index / 52 % 2 == 0 ? 0 : Depth - length, thickness, length, bottom, WallHeight);
    }

    private static Footprint GetFacadeFootprint(double length, double thickness, double position, int side, double bottom, double height)
    {
        return side switch
        {
            0 => new Footprint(Snap(position * (Width - length)), 0, length, thickness, bottom, height),
            1 => new Footprint(Width, Snap(position * (Depth - length)), thickness, length, bottom, height),
            2 => new Footprint(Snap(position * (Width - length)), Depth, length, thickness, bottom, height),
            _ => new Footprint(0, Snap(position * (Depth - length)), thickness, length, bottom, height)
        };
    }

    /// <summary>
    ///     Computes a point of the unit square that is far from the points of the previous indexes.
    /// </summary>
    /// <remarks>The numbers are the steps of the <see href="https://extremelearning.com.au/unreasonable-effectiveness-of-quasirandom-sequences/">R2 sequence</see>.</remarks>
    private static (double First, double Second) GetPosition(int index)
    {
        return ((0.5 + index * 0.7548776662) % 1, (0.5 + index * 0.5698402910) % 1);
    }

    private static double Snap(double value)
    {
        return Math.Round(value * 4) / 4;
    }
}

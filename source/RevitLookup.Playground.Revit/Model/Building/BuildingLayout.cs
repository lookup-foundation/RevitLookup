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

using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Building;

/// <summary>
///     Places the elements in an office building of 42 x 24 m with a wing.
/// </summary>
internal static class BuildingLayout
{
    /// <summary>
    ///     The size of the building along the X axis in meters.
    /// </summary>
    public const double Width = 42;

    /// <summary>
    ///     The size of the building along the Y axis in meters.
    /// </summary>
    public const double Depth = 24;

    /// <summary>
    ///     The distance between two grid lines in meters.
    /// </summary>
    public const double Bay = 6;

    /// <summary>
    ///     The distance between two levels in meters.
    /// </summary>
    public const double StoreyHeight = 4;

    private const int RoofIndex = 5;
    private const int BasementIndex = 6;

    /// <summary>
    ///     The number of the storeys with a facade.
    /// </summary>
    private const int FacadeStoreyCount = 4;

    /// <summary>
    ///     Gets the levels.
    /// </summary>
    public static IReadOnlyList<LevelLayout> Levels { get; } =
    [
        new("Level 1", 0),
        new("Level 2", StoreyHeight),
        new("Level 3", 2 * StoreyHeight),
        new("Level 4", 3 * StoreyHeight),
        new("Level 5", 4 * StoreyHeight),
        new("Roof", 5 * StoreyHeight),
        new("Basement", -StoreyHeight),
        new("Parking", -2 * StoreyHeight)
    ];

    /// <summary>
    ///     Finds the next level over a level.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <returns>The next level, or <see langword="null" /> for the highest one.</returns>
    public static LevelLayout? FindNextLevel(LevelLayout level)
    {
        return Levels.Where(other => other.ElevationMeters > level.ElevationMeters).MinBy(static other => other.ElevationMeters);
    }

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
            "Windows" when category.TypeNames[category.GetTypeIndex(index)] == OpeningLayout.SkylightType => RoofIndex,
            "Walls" when WallConstructions.FindStackedOwner(index) is { } ownerIndex => GetLevelIndex(category, ownerIndex),
            "Walls" when category.TypeNames[category.GetTypeIndex(index)] is var type && (type.StartsWith("Foundation", StringComparison.Ordinal) || type.StartsWith("Retaining", StringComparison.Ordinal)) => BasementIndex,
            "Walls" when !category.TypeNames[category.GetTypeIndex(index)].StartsWith("Interior", StringComparison.Ordinal) => index % 11 % FacadeStoreyCount,
            "Windows" => index % 11 % FacadeStoreyCount,
            "Doors" when category.TypeNames[category.GetTypeIndex(index)] == OpeningLayout.CurtainWallDoorType => index % 11 % FacadeStoreyCount,
            _ => (index % 11 % 6) switch
            {
                > 3 => BasementIndex,
                var level => level
            }
        };
    }

    /// <summary>
    ///     Determines whether an element has geometry.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true" /> if <see cref="CreateGeometry" /> returns the geometry of the element; otherwise, <see langword="false" />.</returns>
    public static bool HasGeometry(SampleElement element)
    {
        return element is not SampleElementType && (element.Category.HasLevel || element.Category.Name == "Grids");
    }

    /// <summary>
    ///     Creates the geometry of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The geometry, or <see langword="null" /> if the element has none. The category and the index of the element define its sizes.</returns>
    public static ElementGeometry? CreateGeometry(SampleElement element)
    {
        if (!HasGeometry(element))
        {
            return null;
        }

        var random = element.Document.CreateRandom($"{element.Category.Name}/{element.Index}");

        return element switch
        {
            SampleWall { StackedOwner: { } owner } member => WallLayout.CreateMember(member, owner),
            SampleWall wall => WallLayout.Create(wall, random),
            SampleRoom room => RoomLayout.Create(room, random),
            SampleFamilyInstance { IsPanel: true } panel => CurtainPanelLayout.Create(panel),
            SampleFamilyInstance { IsOpening: true } opening => OpeningLayout.Create(opening, random),
            { Category.Name: "Floors" } => FloorLayout.Create(element, random),
            { Category.Name: "Structural Columns" } => StructureLayout.CreateColumn(element, random),
            { Category.Name: "Structural Framing" } => StructureLayout.CreateBeam(element, random),
            { Category.Name: "Ducts" } => DuctLayout.Create(element, random),
            { Category.Name: "Grids" } => GridLayout.Create(element.Index, random),
            _ => FamilyLayout.Create(element, random)
        };
    }

    /// <summary>
    ///     Computes a point of the unit square that is far from the points of the previous indexes.
    /// </summary>
    /// <param name="index">The index of the element.</param>
    /// <returns>The coordinates from 0 to 1.</returns>
    /// <remarks>The numbers are the steps of the <see href="https://extremelearning.com.au/unreasonable-effectiveness-of-quasirandom-sequences/">R2 sequence</see>.</remarks>
    public static (double First, double Second) GetPosition(int index)
    {
        return ((0.5 + index * 0.7548776662) % 1, (0.5 + index * 0.5698402910) % 1);
    }

    /// <summary>
    ///     Rounds a coordinate to the step of 250 mm.
    /// </summary>
    /// <param name="value">The coordinate in meters.</param>
    /// <returns>The nearest step.</returns>
    public static double Snap(double value)
    {
        return Math.Round(value * 4) / 4;
    }
}

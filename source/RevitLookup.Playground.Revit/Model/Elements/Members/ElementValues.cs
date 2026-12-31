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

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Selects the relations of the elements.
/// </summary>
internal static class ElementValues
{
    /// <summary>
    ///     Determines whether a person fixed the place of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true" /> if the element doesn't move; otherwise, <see langword="false" />.</returns>
    public static bool IsPinned(SampleElement element)
    {
        var share = element.Category.Name switch
        {
            "RVT Links" => 1,
            "Grids" or "Levels" => 0.9f,
            "Structural Columns" => 0.4f,
            _ when element is SampleElementType || !element.Category.HasLevel => 0,
            _ => 0.05f
        };

        return element.CreateRandom("Pinned").Bool(share);
    }

    /// <summary>
    ///     Selects the elements whose geometry is joined with an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The floors of a wall or the walls of a floor.</returns>
    public static IReadOnlyList<SampleElement> FindJoinedElements(SampleElement element)
    {
        return element switch
        {
            SampleWall wall => [.. element.Document.GetElements("Floors").OfType<SampleFloor>().Where(floor => IsJoined(wall, floor))],
            SampleFloor floor => [.. element.Document.GetElements("Walls").OfType<SampleWall>().Where(wall => IsJoined(wall, floor))],
            _ => []
        };
    }

    /// <summary>
    ///     Selects the walls at one end of an element.
    /// </summary>
    /// <param name="element">The element with an axis.</param>
    /// <param name="end">The number of the end, 0 or 1.</param>
    /// <returns>The walls of the same level.</returns>
    public static IReadOnlyList<SampleElement> FindJoinedWalls(SampleElement element, int end)
    {
        var axis = element.Geometry!.Axis!;
        var point = ElementBox.Create([end == 0 ? axis.Start : axis.End]);

        return [.. element.Document.GetElements("Walls").Where(wall => wall != element && wall.Level == element.Level && wall.Geometry!.Box.Intersects(point))];
    }

    private static bool IsJoined(SampleWall wall, SampleFloor floor)
    {
        // Revit joins only the elements of the same design option
        return wall.Level == floor.Level && IdentityValues.FindDesignOption(wall) is null && wall.Document.CreateRandom($"Joined/{wall.Index}/{floor.Index}").Bool(0.5f) && wall.Geometry!.Box.Intersects(floor.Geometry!.Box);
    }
}

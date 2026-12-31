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

using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Building;

/// <summary>
///     Divides the curtain walls into panels.
/// </summary>
/// <remarks>Each panel belongs to one wall. A row with one panel less than the other rows ends with a double panel.</remarks>
internal static class CurtainPanelLayout
{
    /// <summary>
    ///     The ratio of the height of a panel to its width in a curtain wall that is one storey high.
    /// </summary>
    private const double PanelRatio = 1.5;

    /// <summary>
    ///     Finds the wall of a panel.
    /// </summary>
    /// <param name="panel">The panel.</param>
    /// <returns>The curtain wall.</returns>
    public static SampleWall GetWall(SampleFamilyInstance panel)
    {
        var walls = panel.Document.CurtainWalls;

        return walls[panel.Index % walls.Count];
    }

    /// <summary>
    ///     Returns the number of the panels in a wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns>The number, or 0 if the wall isn't a curtain wall.</returns>
    public static int GetPanelCount(SampleWall wall)
    {
        var walls = wall.Document.CurtainWalls;

        return walls.IndexOf(wall) is var wallIndex and >= 0 ? (wall.Document.PanelCount - wallIndex + walls.Count - 1) / walls.Count : 0;
    }

    /// <summary>
    ///     Returns the index of a panel in its category.
    /// </summary>
    /// <param name="wall">The wall with the panel.</param>
    /// <param name="cell">The position of the panel in the wall.</param>
    /// <returns>The index.</returns>
    public static int GetPanelIndex(SampleWall wall, int cell)
    {
        var walls = wall.Document.CurtainWalls;

        return cell * walls.Count + walls.IndexOf(wall);
    }

    /// <summary>
    ///     Computes the grid of a curtain wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns>The number of the rows and the number of the columns.</returns>
    public static (int Rows, int Columns) GetGrid(SampleWall wall)
    {
        var panelCount = GetPanelCount(wall);
        var rowCount = Math.Max(1, (int)Math.Round(Math.Sqrt(panelCount * wall.HeightMillimeters / (wall.LengthMillimeters * PanelRatio))));

        return (rowCount, (panelCount + rowCount - 1) / rowCount);
    }

    /// <summary>
    ///     Creates the geometry of a panel.
    /// </summary>
    /// <param name="panel">The panel.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(SampleFamilyInstance panel)
    {
        var wall = GetWall(panel);
        var (rowCount, columnCount) = GetGrid(wall);
        var (width, height) = (wall.LengthMillimeters / 1000 / columnCount, wall.HeightMillimeters / 1000 / rowCount);
        var (row, column, span) = GetCell(panel.Index / panel.Document.CurtainWalls.Count, rowCount, columnCount, rowCount * columnCount - GetPanelCount(wall));

        var axis = wall.Geometry!.Axis!;
        var place = axis.Start + (axis.End - axis.Start).Normalize() * (width * (column + span / 2d));

        return OpeningLayout.CreateInsert(wall, new PlanPoint(place.X, place.Y), width * span, wall.BaseMeters + height * row, height);
    }

    /// <summary>
    ///     Finds the place of a panel. The first rows have one panel less if the panels don't fill the grid.
    /// </summary>
    private static (int Row, int Column, int Span) GetCell(int cell, int rowCount, int columnCount, int shortRowCount)
    {
        var shortCellCount = shortRowCount * (columnCount - 1);
        if (cell >= shortCellCount)
        {
            return (shortRowCount + (cell - shortCellCount) / columnCount, (cell - shortCellCount) % columnCount, 1);
        }

        var column = cell % (columnCount - 1);

        return (cell / (columnCount - 1), column, column == columnCount - 2 ? 2 : 1);
    }
}

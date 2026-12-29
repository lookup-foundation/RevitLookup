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
using RevitLookup.Playground.Revit.Model.Building;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the grid of a curtain wall.
/// </summary>
internal static class CurtainGridValues
{
    private static readonly string[] Alignments = ["Beginning", "Center", "End", "NoJustify"];

    /// <summary>
    ///     Creates the grid.
    /// </summary>
    /// <param name="wall">The curtain wall.</param>
    /// <returns>The grid with the panels of the wall.</returns>
    public static SampleObject Create(SampleWall wall)
    {
        var (rowCount, columnCount) = CurtainPanelLayout.GetGrid(wall);

        return new SampleObject("Autodesk.Revit.DB.CurtainGrid", "CurtainGrid")
        {
            Description = $"{rowCount} x {columnCount}",
            Values = memberName => memberName switch
            {
                "NumPanels" => wall.Document.GetPanels(wall).Count(),
                "GetPanelIds" => Collection([.. wall.Document.GetPanels(wall)]),
                "GetUnlockedPanelIds" => Collection([.. wall.Document.GetPanels(wall).Where(static panel => panel.CreateRandom("IsUnlocked").Bool(0.1f))]),
                "GetCurtainCells" => new SampleCollection(CurtainPanelLayout.GetPanelCount(wall), () => Enumerable.Range(1, CurtainPanelLayout.GetPanelCount(wall)).Select(static number => new SampleObject("Autodesk.Revit.DB.CurtainCell", $"Cell {number}"))),
                "NumULines" => rowCount - 1,
                "NumVLines" => columnCount - 1,
                "GetUGridLineIds" => CreateLines(wall, 0, rowCount - 1),
                "GetVGridLineIds" => CreateLines(wall, rowCount - 1, columnCount - 1),
                // The families of the model define no mullions
                "GetMullionIds" or "GetUnlockedMullionIds" => EmptyCollection,
                "Grid1Angle" or "Grid2Angle" or "Grid1Offset" or "Grid2Offset" => 0,
                "Grid1Justification" or "Grid2Justification" => Enumeration(SelectAlignment(wall, memberName)),
                "Document" => wall.Document,
                _ => null
            }
        };
    }

    private static SampleCollection CreateLines(SampleWall wall, int firstNumber, int count)
    {
        return new SampleCollection(count, () => Enumerable.Range(firstNumber, count).Select(number => ProjectElement.CreateGridLine(wall, number)));
    }

    /// <summary>
    ///     Selects the start of the grid. The type defines it for each of its walls.
    /// </summary>
    private static string SelectAlignment(SampleWall wall, string memberName)
    {
        return SampleRandom.Create($"CurtainGrid/{wall.Name}/{memberName}").WeightedRandom(Alignments, [0.45f, 0.35f, 0.1f, 0.1f]);
    }
}

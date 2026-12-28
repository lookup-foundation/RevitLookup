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
using RevitLookup.Playground.Model.Building;
using RevitLookup.Playground.Model.Geometry;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Represents an instance of a loaded family.
/// </summary>
/// <param name="document">The document that contains the instance.</param>
/// <param name="category">The category of the instance.</param>
/// <param name="index">The index of the instance in the category.</param>
/// <param name="id">The ID of the instance.</param>
internal sealed class SampleFamilyInstance(SampleDocument document, SampleCategory category, int index, long id) : SampleElement(document, category, index, id, category.ElementClass)
{
    private SampleWall? _host;

    /// <summary>
    ///     Gets a value indicating whether the instance cuts an opening in a wall.
    /// </summary>
    public bool IsOpening => Category.Name is "Doors" or "Windows";

    /// <inheritdoc />
    /// <remarks>A door and a window have a mark, which schedules and drawings contain.</remarks>
    public override string Description => IsOpening && Mark is { Length: > 0 } mark ? mark : base.Description;

    /// <inheritdoc />
    public override string? OriginalMark => IsOpening ? $"{Index + 1}" : null;

    /// <summary>
    ///     Finds the wall that contains the instance.
    /// </summary>
    /// <returns>The wall, or <see langword="null" /> if the instance has no host.</returns>
    public SampleWall? FindHost()
    {
        return IsOpening && Name != OpeningLayout.SkylightType ? _host ??= FindSuitableWall() : null;
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return memberName switch
        {
            "Symbol" => ElementType is { } elementType ? elementType : NullObject,
            "Host" => FindHost() is { } host ? host : NullObject,
            "Room" or "ToRoom" when Category.Name is "Doors" or "Furniture" && Document.GetElements("Rooms") is { Count: > 0 } rooms => rooms[Index % rooms.Count],
            "HandOrientation" => GetOrientation(Geometry!.QuarterTurns),
            "FacingOrientation" => GetOrientation(Geometry!.QuarterTurns + 1),
            "HostParameter" => FindHost()?.Geometry!.Axis is { } axis ? SampleGeometry.ToFeet(axis.GetDistance(Geometry!.Position!.Value)) : new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "The family instance has no host."),
            "HandFlipped" => Index % 3 == 1,
            "FacingFlipped" => Index % 5 == 2,
            "CanFlipHand" or "CanFlipFacing" => IsOpening,
            "StructuralType" => Enumeration(Category.Name switch
            {
                "Structural Columns" => "Column",
                "Structural Framing" => "Beam",
                _ => "NonStructural"
            }),
            "StructuralUsage" => Enumeration(Category.Name switch
            {
                "Structural Columns" => "Column",
                "Structural Framing" => "Girder",
                _ => "Undefined"
            }),
            "HasSpatialElementCalculationPoint" => false,
            "GetSpatialElementCalculationPoint" => new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "The family instance has no spatial element calculation point."),
            _ => base.GetValue(memberName)
        };
    }

    /// <summary>
    ///     Finds the next wall that can contain the opening. The openings start from different walls.
    /// </summary>
    private SampleWall? FindSuitableWall()
    {
        var walls = Document.Walls;

        return Enumerable.Range(0, walls.Count).Select(offset => walls[(Index * 3 + offset) % walls.Count]).FirstOrDefault(wall => OpeningLayout.CanContain(wall, this));
    }

    private static VectorValue GetOrientation(int quarterTurns)
    {
        return (quarterTurns % 4) switch
        {
            0 => Vector(1, 0, 0),
            1 => Vector(0, 1, 0),
            2 => Vector(-1, 0, 0),
            _ => Vector(0, -1, 0)
        };
    }
}

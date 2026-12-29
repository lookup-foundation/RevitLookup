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

using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Geometry;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents an instance of a loaded family.
/// </summary>
/// <param name="document">The document that contains the instance.</param>
/// <param name="category">The category of the instance.</param>
/// <param name="index">The index of the instance in the category.</param>
/// <param name="id">The ID of the instance.</param>
internal sealed class SampleFamilyInstance(SampleDocument document, SampleCategory category, int index, long id) : SampleElement(document, category, index, id, category.ElementClass)
{
    /// <summary>
    ///     Gets a value indicating whether the instance cuts an opening in a wall.
    /// </summary>
    public bool IsOpening => Category.Name is "Doors" or "Windows";

    /// <summary>
    ///     Gets a value indicating whether the instance is a panel of a curtain wall.
    /// </summary>
    public bool IsPanel => Category.Name == "Curtain Panels";

    /// <inheritdoc />
    public override LevelLayout? Level => IsPanel ? CurtainPanelLayout.GetWall(this).Level : base.Level;

    /// <inheritdoc />
    /// <remarks>A door and a window have a mark, which schedules and drawings contain.</remarks>
    public override string Description => IsOpening && Mark is { Length: > 0 } mark ? mark : base.Description;

    /// <inheritdoc />
    public override string? OriginalMark => IsOpening ? $"{Index + 1}" : base.OriginalMark;

    /// <summary>
    ///     Finds the wall that contains the instance.
    /// </summary>
    /// <returns>The wall, or <see langword="null" /> if the instance has no host.</returns>
    public SampleWall? FindHost()
    {
        return IsPanel ? CurtainPanelLayout.GetWall(this) : Document.Openings.FindPart(this)?.Wall;
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return memberName switch
        {
            "Symbol" => ElementType is { } elementType ? elementType : NullObject,
            "Host" => FindHost() is { } host ? host : NullObject,
            "HostParameter" => FindHost()?.Geometry!.Axis is { } axis && !IsPanel ? SampleGeometry.ToFeet(axis.GetDistance(Geometry!.Position!.Value)) : new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "The family instance has no host."),
            "HandFlipped" => IsOpening && CreateRandom(memberName).Bool(0.4f),
            "FacingFlipped" => IsOpening && CreateRandom(memberName).Bool(0.25f),
            "CanFlipHand" or "CanFlipFacing" => IsOpening,
            "StructuralType" => Enumeration(Category.Name switch
            {
                "Structural Columns" => "Column",
                "Structural Framing" => "Beam",
                _ => "NonStructural"
            }),
            "StructuralUsage" when Category.Name != "Structural Framing" => Enumeration(Category.Name switch
            {
                "Structural Columns" => "Column",
                _ => "Undefined"
            }),
            _ => base.GetValue(memberName)
        };
    }
}

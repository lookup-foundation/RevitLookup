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
///     Represents a duct.
/// </summary>
/// <param name="document">The document that contains the duct.</param>
/// <param name="category">The category of the ducts.</param>
/// <param name="index">The index of the duct.</param>
/// <param name="id">The ID of the duct.</param>
internal sealed class SampleDuct(SampleDocument document, SampleCategory category, int index, long id) : SampleElement(document, category, index, id, category.ElementClass)
{
    /// <summary>
    ///     Gets a value indicating whether the section of the duct is a circle.
    /// </summary>
    public bool IsRound => Name == DuctLayout.RoundType;

    /// <summary>
    ///     Gets the solid of the duct.
    /// </summary>
    public SampleSolid Solid => Geometry!.Solid!;

    /// <summary>
    ///     Gets the width of the section, or the diameter of a circle, in meters.
    /// </summary>
    public double Width => Solid.Section.Outline.Max(static curve => curve.Start.X) * 2;

    /// <summary>
    ///     Gets the height of the section in meters.
    /// </summary>
    public double Height => Geometry!.Box.Size.Z;

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return memberName switch
        {
            "DuctType" => ElementType is { } elementType ? elementType : NullObject,
            "ReferenceLevel" => FindLevel() is { } level ? level : NullObject,
            "Diameter" => IsRound ? SampleGeometry.ToFeet(Width) : CreateShapeFailure("round"),
            "Width" => IsRound ? CreateShapeFailure("rectangular") : SampleGeometry.ToFeet(Width),
            "Height" => IsRound ? CreateShapeFailure("rectangular") : SampleGeometry.ToFeet(Height),
            _ => base.GetValue(memberName)
        };
    }

    private static SampleFailure CreateShapeFailure(string shape)
    {
        return new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", $"The MEP curve's shape is not {shape}.");
    }
}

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

using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Units;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents a room.
/// </summary>
/// <param name="document">The document that contains the room.</param>
/// <param name="category">The category of the rooms.</param>
/// <param name="index">The index of the room.</param>
/// <param name="id">The ID of the room.</param>
internal sealed class SampleRoom(SampleDocument document, SampleCategory category, int index, long id) : SampleElement(document, category, index, id, category.ElementClass)
{
    /// <inheritdoc />
    public override PreviewKind? PreviewKind => Contracts.Inspection.Previews.PreviewKind.RoomBoundary;

    /// <summary>
    ///     Gets the solid of the room.
    /// </summary>
    public SampleSolid Solid => Geometry!.Solid!;

    /// <inheritdoc />
    public override ObjectPreview CreatePreview(ProjectUnits units)
    {
        return new RoomBoundaryPreview
        {
            Loops = [.. Solid.Section.Loops.Select(static loop => new BoundaryLoop { Segments = [.. loop.Select(static curve => new BoundarySegment { Points = [.. curve.Points.Select(CreatePoint)] })] })],
            Area = units.Convert(SampleQuantity.FromSquareMeters(Solid.Section.Area))
        };

        static BoundaryPoint CreatePoint(PlanPoint point) => new() { XMillimeters = Math.Round(point.X * 1000, 3), YMillimeters = Math.Round(point.Y * 1000, 3) };
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return memberName switch
        {
            "Number" => SampleCategory.GetRoomNumber(Index),
            "Area" => SampleGeometry.ToSquareFeet(Solid.Section.Area),
            "Perimeter" => SampleGeometry.ToFeet(Solid.Section.Perimeter),
            "Volume" => SampleGeometry.ToCubicFeet(Solid.Volume),
            "BaseOffset" => 0,
            "LimitOffset" => SampleGeometry.ToFeet(Solid.Length),
            "Level" or "UpperLimit" => FindLevel() is { } level ? level : NullObject,
            "GetDefaultLocation" => SampleGeometry.CreatePoint(Geometry!.Position!.Value),
            "SpatialElementType" => Enumeration("Room"),
            "UnboundedHeight" => SampleGeometry.ToFeet(Solid.Length),
            "ClosedShell" => SampleGeometry.CreateGeometryElement(this, Solid, "GeometryElement"),
            "GetBoundarySegments" => new SampleCollection(1, () => [new SampleObject("System.Collections.Generic.IList`1[Autodesk.Revit.DB.BoundarySegment]", "Finish") { Description = $"{Solid.Section.Outline.Count} segments" }]) { Unit = "variants" },
            _ => base.GetValue(memberName)
        };
    }
}

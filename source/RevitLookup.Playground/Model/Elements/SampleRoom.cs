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
using RevitLookup.Playground.Model.Geometry;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Represents a room.
/// </summary>
/// <param name="document">The document that contains the room.</param>
/// <param name="category">The category of the rooms.</param>
/// <param name="index">The index of the room.</param>
/// <param name="id">The ID of the room.</param>
internal sealed class SampleRoom(SampleDocument document, SampleCategory category, int index, long id) : SampleElement(document, category, index, id, category.ElementClass)
{
    private const double ColumnSize = 0.6;

    /// <inheritdoc />
    public override PreviewKind? PreviewKind => Contracts.Inspection.Previews.PreviewKind.RoomBoundary;

    /// <summary>
    ///     Gets the area of the room.
    /// </summary>
    public double AreaSquareMeters => Footprint.Width * Footprint.Depth - ColumnSize * ColumnSize;

    /// <summary>
    ///     Gets the length of the boundary.
    /// </summary>
    public double PerimeterMeters => (Footprint.Width + Footprint.Depth) * 2;

    private Footprint Footprint => BuildingLayout.GetFootprint(this)!.Value;

    /// <inheritdoc />
    /// <remarks>A structural column cuts a corner of the room.</remarks>
    public override ObjectPreview CreatePreview()
    {
        var points = GetCorners().Select(static corner => new BoundaryPoint { XMillimeters = corner.X * 1000, YMillimeters = corner.Y * 1000 }).ToArray();
        var segments = points.Select((point, index) => new BoundarySegment { Points = [point, points[(index + 1) % points.Length]] });

        return new RoomBoundaryPreview { Loops = [new BoundaryLoop { Segments = segments.ToArray() }] };
    }

    /// <inheritdoc />
    protected override SampleValue? GetValue(string memberName)
    {
        return memberName switch
        {
            "Number" => SampleCategory.GetRoomNumber(Index),
            "Area" => SampleGeometry.ToSquareFeet(AreaSquareMeters),
            "Perimeter" => SampleGeometry.ToFeet(PerimeterMeters),
            "Volume" => Math.Round(SampleGeometry.ToSquareFeet(AreaSquareMeters) * SampleGeometry.ToFeet(Footprint.Height), 10),
            "BaseOffset" => 0,
            "LimitOffset" => SampleGeometry.ToFeet(Footprint.Height),
            "Level" or "UpperLimit" => FindLevel() is { } level ? level : NullObject,
            "SpatialElementType" => Enumeration("Room"),
            "UnboundedHeight" => SampleGeometry.ToFeet(Footprint.Height),
            "GetBoundarySegments" => new SampleCollection(1, () => [new SampleObject("System.Collections.Generic.IList`1[Autodesk.Revit.DB.BoundarySegment]", "Finish") { Description = $"{GetCorners().Count} segments" }]) { Unit = "variants" },
            _ => base.GetValue(memberName)
        };
    }

    private IReadOnlyList<(double X, double Y)> GetCorners()
    {
        var footprint = Footprint;
        var right = footprint.X + footprint.Width;
        var top = footprint.Y + footprint.Depth;

        return
        [
            (footprint.X + ColumnSize, footprint.Y),
            (right, footprint.Y),
            (right, top),
            (footprint.X, top),
            (footprint.X, footprint.Y + ColumnSize),
            (footprint.X + ColumnSize, footprint.Y + ColumnSize)
        ];
    }
}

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

using Avalonia;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents the boundary of a room.
/// </summary>
/// <param name="Loops">The segments of each closed loop in millimeters.</param>
internal sealed record BoundaryPicture(IReadOnlyList<OutlineLoop> Loops) : Picture
{
    /// <summary>
    ///     Creates a <see cref="BoundaryPicture" /> from the data of a descriptor.
    /// </summary>
    /// <param name="preview">The data.</param>
    /// <returns>The <see cref="BoundaryPicture" />, or <see langword="null" /> if no loop has an area.</returns>
    public static BoundaryPicture? Create(RoomBoundaryPreview preview)
    {
        // The end of a segment is the start of the next one
        if (!preview.Loops.Any(static loop => loop.Segments.SelectMany(static segment => segment.Points.SkipLast(1)).Count() > 2))
        {
            return null;
        }

        return new BoundaryPicture(preview.Loops.Select(static loop => new OutlineLoop(loop.Segments.Select(CreateSegment).ToArray())).ToArray());
    }

    private static IReadOnlyList<Vector3D> CreateSegment(BoundarySegment segment)
    {
        return segment.Points.Select(static point => new Vector3D(point.XMillimeters, point.YMillimeters, 0)).ToArray();
    }
}

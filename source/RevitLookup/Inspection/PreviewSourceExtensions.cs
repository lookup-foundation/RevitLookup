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

using Autodesk.Revit.DB;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Descriptors.Previews;
using CompoundStructureLayer = RevitLookup.Contracts.Inspection.Previews.CompoundStructureLayer;

namespace RevitLookup.Inspection;

/// <summary>
///     Contains extension members for <see cref="PreviewSource" />.
/// </summary>
internal static class PreviewSourceExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="PreviewSource" />.
    /// </summary>
    /// <param name="source">The object of Revit that a picture shows.</param>
    extension(PreviewSource source)
    {
        /// <summary>
        ///     Gets the kind of the drawing in the contract, or <see langword="null" /> if the contract has no such kind.
        /// </summary>
        public PreviewKind? Kind => source switch
        {
            CompoundStructureSource => PreviewKind.CompoundStructure,
            BoundarySource => PreviewKind.RoomBoundary,
            SheetSource or ColorSource or DimensionsSource or ShapeSource => null
        };

        /// <summary>
        ///     Reads the data of the drawing and converts them to the contract.
        /// </summary>
        /// <param name="document">The document that contains the materials of the layers.</param>
        /// <returns>The data of the drawing, or <see langword="null" /> if the contract has no such kind.</returns>
        public ObjectPreview? ToContract(Document document)
        {
            return source switch
            {
                CompoundStructureSource structure => new CompoundStructurePreview { Layers = [.. structure.Structure.GetLayers().Select(layer => ConvertLayer(layer, document))] },
                BoundarySource boundary => new RoomBoundaryPreview { Loops = [.. boundary.Element.GetBoundarySegments(new SpatialElementBoundaryOptions()).Select(ConvertLoop)] },
                SheetSource or ColorSource or DimensionsSource or ShapeSource => null
            };
        }
    }

    private static CompoundStructureLayer ConvertLayer(Autodesk.Revit.DB.CompoundStructureLayer layer, Document document)
    {
        var material = document.GetElement(layer.MaterialId) as Material;
        return new CompoundStructureLayer
        {
            Function = layer.Function.ToString(),
            Material = material?.Name,
            Color = material?.Color is { IsValid: true } color ? $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}" : null,
            WidthMillimeters = ConvertToMillimeters(layer.Width)
        };
    }

    private static BoundaryLoop ConvertLoop(IList<BoundarySegment> segments)
    {
        return new BoundaryLoop { Points = [.. segments.SelectMany(GetPoints)] };

        // The last point of a segment is the first point of the next segment
        static IEnumerable<BoundaryPoint> GetPoints(BoundarySegment segment)
        {
            var points = segment.GetCurve().Tessellate();
            return points.Take(points.Count - 1).Select(static point => new BoundaryPoint
            {
                XMillimeters = ConvertToMillimeters(point.X),
                YMillimeters = ConvertToMillimeters(point.Y)
            });
        }
    }

    private static double ConvertToMillimeters(double feet)
    {
        return UnitUtils.ConvertFromInternalUnits(feet, UnitTypeId.Millimeters);
    }
}

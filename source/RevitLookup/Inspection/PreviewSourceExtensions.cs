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
using RevitLookup.Geometry.Shapes;
using RevitLookup.Inspection.Values;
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
            DimensionsSource or ShapeSource => PreviewKind.Shape,
            SheetSource or ColorSource => null
        };

        /// <summary>
        ///     Reads the data of the drawing and converts them to the contract.
        /// </summary>
        /// <param name="document">The document of the object.</param>
        /// <param name="documentId">The identifier of the document.</param>
        /// <param name="path">The path that opens the object.</param>
        /// <returns>The data of the drawing, or <see langword="null" /> if the contract has no such kind or the geometry is empty.</returns>
        public ObjectPreview? ToContract(Document document, string documentId, string path)
        {
            return source switch
            {
                CompoundStructureSource structure => new CompoundStructurePreview { Layers = [.. structure.Structure.GetLayers().Select(layer => ConvertLayer(layer, document))] },
                BoundarySource boundary => new RoomBoundaryPreview { Loops = [.. boundary.Element.GetBoundarySegments(new SpatialElementBoundaryOptions()).Select(ConvertLoop)] },
                DimensionsSource or ShapeSource => RevitShapes.Convert(source) is { } shape ? ShapePreviews.Create(shape, documentId, path) : null,
                SheetSource or ColorSource => null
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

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
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Descriptors.Previews;
using RevitLookup.Inspection.Objects;
using RevitLookup.Inspection.Values;
using BoundarySegment = RevitLookup.Contracts.Inspection.Previews.BoundarySegment;
using CompoundStructureLayer = RevitLookup.Contracts.Inspection.Previews.CompoundStructureLayer;

namespace RevitLookup.Inspection.Previews;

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
        ///     Gets the kind of the drawing in the contract.
        /// </summary>
        public PreviewKind Kind => source switch
        {
            CompoundStructureSource => PreviewKind.CompoundStructure,
            BoundarySource => PreviewKind.RoomBoundary,
            DimensionsSource or ShapeSource => PreviewKind.Shape,
            SheetSource => PreviewKind.Sheet,
            ColorSource => PreviewKind.Color,
            ImageSource => PreviewKind.Image
        };

        /// <summary>
        ///     Reads the data of the drawing and converts them to the contract.
        /// </summary>
        /// <param name="document">The document of the object.</param>
        /// <param name="documentId">The identifier of the document.</param>
        /// <param name="path">The path that opens the object.</param>
        /// <param name="converter">The converter to the units of the response.</param>
        /// <returns>The data of the drawing, or <see langword="null" /> if the geometry or the sheet is empty.</returns>
        /// <remarks><see cref="RevitImages" /> reads the pixels of an image, because an image belongs to no document.</remarks>
        public ObjectPreview? ToContract(Document document, string documentId, string path, QuantityConverter converter)
        {
            return source switch
            {
                CompoundStructureSource structure => ConvertStructure(structure.Structure, document, documentId, converter),
                BoundarySource boundary => new RoomBoundaryPreview { Loops = [.. boundary.Element.GetBoundarySegments(new SpatialElementBoundaryOptions()).Select(ConvertLoop)], Area = converter.Convert(boundary.Element.Area, SpecTypeId.Area) },
                DimensionsSource or ShapeSource => RevitShapes.Convert(source) is { } shape ? ShapePreviews.Create(shape, documentId, path) with { Size = shape is BoxModel box ? ConvertSize(box, converter) : null } : null,
                SheetSource sheet => ConvertSheet(sheet.Sheet, document, converter),
                ColorSource color => new ColorPreview { Color = FormatColor(color.Color) },
                ImageSource => null
            };
        }
    }

    private static CompoundStructurePreview ConvertStructure(CompoundStructure structure, Document document, string documentId, QuantityConverter converter)
    {
        var layers = structure.GetLayers();

        return new CompoundStructurePreview
        {
            Layers = [.. layers.Select(layer => ConvertLayer(layer, document, documentId, converter))],
            Width = converter.Convert(layers.Sum(static layer => layer.Width), SpecTypeId.Length)
        };
    }

    private static CompoundStructureLayer ConvertLayer(Autodesk.Revit.DB.CompoundStructureLayer layer, Document document, string documentId, QuantityConverter converter)
    {
        var material = document.GetElement(layer.MaterialId) as Material;
        return new CompoundStructureLayer
        {
            Function = layer.Function.ToString(),
            Material = material?.Name,
            MaterialElement = material is null ? null : new ElementReference { DocumentId = documentId, ElementId = material.Id.ToInt64() },
            Color = material?.Color is { IsValid: true } color ? FormatColor(color) : null,
            WidthMillimeters = ConvertToMillimeters(layer.Width),
            Width = converter.Convert(layer.Width, SpecTypeId.Length)
        };
    }

    /// <summary>
    ///     Converts the sides of a box.
    /// </summary>
    /// <remarks>The second corner of a rotated box can have a smaller coordinate than the first one.</remarks>
    private static IReadOnlyList<QuantityValue> ConvertSize(BoxModel box, QuantityConverter converter)
    {
        return [converter.ConvertDistance(box.Min.X, box.Max.X), converter.ConvertDistance(box.Min.Y, box.Max.Y), converter.ConvertDistance(box.Min.Z, box.Max.Z)];
    }

    private static BoundaryLoop ConvertLoop(IList<Autodesk.Revit.DB.BoundarySegment> segments)
    {
        return new BoundaryLoop
        {
            Segments = [.. segments.Select(static segment => new BoundarySegment { Points = [.. segment.GetCurve().Tessellate().Select(ConvertPoint)] })]
        };
    }

    private static BoundaryPoint ConvertPoint(XYZ point)
    {
        return new BoundaryPoint
        {
            XMillimeters = ConvertToMillimeters(point.X),
            YMillimeters = ConvertToMillimeters(point.Y)
        };
    }

    private static SheetPreview? ConvertSheet(ViewSheet sheet, Document document, QuantityConverter converter)
    {
        var (min, max) = GetFrame(sheet, document);

        if (max.U <= min.U || max.V <= min.V)
        {
            return null;
        }

        return new SheetPreview
        {
            WidthMillimeters = ConvertToMillimeters(max.U - min.U),
            HeightMillimeters = ConvertToMillimeters(max.V - min.V),
            Width = converter.ConvertDistance(min.U, max.U),
            Height = converter.ConvertDistance(min.V, max.V),
            Viewports =
            [
                .. sheet.GetAllViewports()
                    .Select(viewportId => document.GetElement(viewportId))
                    .OfType<Viewport>()
                    .Select(viewport => ConvertViewport(viewport, min, document))
            ]
        };
    }

    private static SheetViewport ConvertViewport(Viewport viewport, UV origin, Document document)
    {
        using var outline = viewport.GetBoxOutline();
        var min = outline.MinimumPoint;
        var max = outline.MaximumPoint;

        return new SheetViewport
        {
            Name = document.GetElement(viewport.ViewId).Name,
            XMillimeters = ConvertToMillimeters(min.X - origin.U),
            YMillimeters = ConvertToMillimeters(min.Y - origin.V),
            WidthMillimeters = ConvertToMillimeters(max.X - min.X),
            HeightMillimeters = ConvertToMillimeters(max.Y - min.Y)
        };
    }

    private static (UV Min, UV Max) GetFrame(ViewSheet sheet, Document document)
    {
        using var filter = new ElementOwnerViewFilter(sheet.Id);
        using var collector = new FilteredElementCollector(document);
        var titleBlock = collector
            .OfCategory(BuiltInCategory.OST_TitleBlocks)
            .WhereElementIsNotElementType()
            .WherePasses(filter)
            .FirstElement();

        if (titleBlock?.get_BoundingBox(sheet) is { } box)
        {
            return (new UV(box.Min.X, box.Min.Y), new UV(box.Max.X, box.Max.Y));
        }

        // A sheet without a title block has the bounds of its views
        var outline = sheet.Outline;

        return (outline.Min, outline.Max);
    }

    private static string FormatColor(Color color)
    {
        return $"#{color.Red:X2}{color.Green:X2}{color.Blue:X2}";
    }

    private static double ConvertToMillimeters(double feet)
    {
        return UnitUtils.ConvertFromInternalUnits(feet, UnitTypeId.Millimeters);
    }
}

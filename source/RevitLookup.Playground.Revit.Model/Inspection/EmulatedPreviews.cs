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

using System.Windows.Media.Imaging;
using Autodesk.Revit.DB.Architecture;
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Backend.Inspection.Previews;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Descriptors;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.Model.Views;
using DrawingColor = System.Drawing.Color;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Reads the drawings and the geometry of the emulated Revit.
/// </summary>
internal sealed class EmulatedPreviews : IRevitPreviews<Document>
{
    private const double MillimetersInMeter = 1000;

    /// <inheritdoc />
    public (int Width, int Height)? GetImageSize(object value)
    {
        return value is BitmapImage { m_proxy: var image } ? (image.Width, image.Height) : null;
    }

    /// <inheritdoc />
    public PreviewKind? GetPreviewKind(Descriptor? descriptor)
    {
        return FindPreview(descriptor) switch
        {
            null => null,
            CompoundStructure => PreviewKind.CompoundStructure,
            Room => PreviewKind.RoomBoundary,
            ViewSheet => PreviewKind.Sheet,
            Color => PreviewKind.Color,
            BitmapImage => PreviewKind.Image,
            _ => PreviewKind.Shape
        };
    }

    /// <inheritdoc />
    public ObjectPreview? ReadPreview(Descriptor? descriptor, PreviewRequest<Document> request)
    {
        return FindPreview(descriptor) switch
        {
            CompoundStructure structure => ReadStructure(structure.m_proxy, request.Quantities),
            Room room => ReadBoundary(room, request.Quantities),
            ViewSheet sheet => ReadSheet(sheet.m_proxy, request.Quantities),
            Color color => new ColorPreview { Color = FormatColor(color) },
            BitmapImage image => image.m_proxy.CreatePreview(request.Limits.MaxWidthPixels ?? int.MaxValue, request.Limits.MaxHeightPixels ?? int.MaxValue),
            _ => null
        };
    }

    /// <inheritdoc />
    public ShapeModel? ReadShape(Descriptor? descriptor, object value)
    {
        if (value is not Element element) return EmulatedShapes.Read(FindPreview(descriptor));
        if (element.m_proxy.Geometry is not { } geometry) return null;

        return EmulatedShapes.ReadBox(geometry.Box);
    }

    private static object? FindPreview(Descriptor? descriptor)
    {
        return (descriptor as SampleDescriptor)?.FindPreview?.Invoke();
    }

    private static CompoundStructurePreview ReadStructure(SampleElement elementType, QuantityConverter<Document> quantities)
    {
        var layers = TypeConstructions.GetLayers(elementType.Name);

        return new CompoundStructurePreview
        {
            Layers = [..layers.Select(layer => ReadLayer(layer, elementType.Document, quantities))],
            Width = ConvertLength(layers.Sum(static layer => layer.WidthMillimeters), quantities)
        };
    }

    private static CompoundStructureLayer ReadLayer(ConstructionLayer layer, SampleDocument document, QuantityConverter<Document> quantities)
    {
        var material = document.FindMaterial(layer.Material);

        return new CompoundStructureLayer
        {
            Function = layer.Function,
            Material = material?.Name,
            MaterialElement = material is null ? null : new ElementReference { DocumentId = document.Id, ElementId = material.Id },
            Color = material?.Object is Material { Color: var color } ? FormatColor(color) : null,
            WidthMillimeters = layer.WidthMillimeters,
            Width = ConvertLength(layer.WidthMillimeters, quantities)
        };
    }

    private static RoomBoundaryPreview ReadBoundary(Room room, QuantityConverter<Document> quantities)
    {
        var solid = room.m_proxy.Solid;

        return new RoomBoundaryPreview
        {
            Loops = [..solid.Section.Loops.Select(loop => new BoundaryLoop { Segments = [..loop.Select(curve => new BoundarySegment { Points = [..solid.Frame.Place(curve).Points.Select(ReadPoint)] })] })],
            Area = quantities.Convert(room.Area, QuantityKind.Area)
        };
    }

    private static BoundaryPoint ReadPoint(SpacePoint point)
    {
        return new BoundaryPoint { XMillimeters = point.X * MillimetersInMeter, YMillimeters = point.Y * MillimetersInMeter };
    }

    private static SheetPreview ReadSheet(SampleElement sheet, QuantityConverter<Document> quantities)
    {
        var (width, height) = SheetLayout.GetFormat(sheet);

        return new SheetPreview
        {
            WidthMillimeters = width,
            HeightMillimeters = height,
            Width = ConvertLength(width, quantities),
            Height = ConvertLength(height, quantities),
            Viewports = [..SheetLayout.GetViewports(sheet).Select(static viewport => ReadViewport(viewport.Place!))]
        };
    }

    private static SheetViewport ReadViewport(SheetPlace place)
    {
        return new SheetViewport { Name = place.View.DisplayName, XMillimeters = place.X, YMillimeters = place.Y, WidthMillimeters = place.Width, HeightMillimeters = place.Height };
    }

    private static QuantityValue ConvertLength(double millimeters, QuantityConverter<Document> quantities)
    {
        return quantities.Convert(SampleQuantity.FromMillimeters(millimeters).InternalValue, QuantityKind.Length);
    }

    private static string FormatColor(Color color)
    {
        return ValueText.FormatColor(DrawingColor.FromArgb(color.Red, color.Green, color.Blue));
    }
}

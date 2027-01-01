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

using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Backend.Inspection.Previews;

/// <summary>
///     Reads the drawings of the objects.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="previews">The drawings and the geometry of the objects of Revit.</param>
/// <param name="documents">The documents of Revit.</param>
/// <param name="units">The units of the documents.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class PreviewReader<TDocument>(IRevitPreviews<TDocument> previews, IRevitDocuments<TDocument> documents, IRevitUnits<TDocument> units) where TDocument : class
{
    /// <summary>
    ///     Reads the drawing of an object.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <param name="source">The object.</param>
    /// <param name="request">The request with the units and the limits of an image.</param>
    /// <returns>The data, or <see langword="null" /> if the object has no drawing.</returns>
    public ObjectPreview? Read(Descriptor? descriptor, InspectedSource<TDocument> source, GetPreviewRequest request)
    {
        var documentId = source.Document is null ? null : documents.GetDocumentId(source.Document);
        var quantities = new QuantityConverter<TDocument>(units, source.Document, request.Units);

        if (previews.GetPreviewKind(descriptor) is not PreviewKind.Shape)
        {
            return previews.ReadPreview(descriptor, new PreviewRequest<TDocument>(source.Document, documentId, quantities, request));
        }

        if (documentId is null || previews.ReadShape(descriptor, source.Value) is not { } shape)
        {
            return null;
        }

        return ShapePreviews.Create(shape, documentId, source.Path) with { Size = shape is BoxModel box ? MeasureSides(box, quantities) : null };
    }

    /// <summary>
    ///     Converts the sides of a box.
    /// </summary>
    /// <remarks>The second corner of a rotated box can have a smaller coordinate than the first one.</remarks>
    private static IReadOnlyList<QuantityValue> MeasureSides(BoxModel box, QuantityConverter<TDocument> quantities)
    {
        return [quantities.ConvertDistance(box.Min.X, box.Max.X), quantities.ConvertDistance(box.Min.Y, box.Max.Y), quantities.ConvertDistance(box.Min.Z, box.Max.Z)];
    }
}

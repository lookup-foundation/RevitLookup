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
using RevitLookup.Backend.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Descriptors.Previews;

namespace RevitLookup.Inspection.Previews;

/// <summary>
///     Represents the drawings and the geometry of the objects in this Revit.
/// </summary>
internal sealed class RevitPreviews : IRevitPreviews<Document>
{
    /// <inheritdoc />
    public (int Width, int Height)? GetImageSize(object value)
    {
        return RevitImages.GetSize(value);
    }

    /// <inheritdoc />
    public PreviewKind? GetPreviewKind(Descriptor? descriptor)
    {
        return (descriptor as IDescriptorPreviewer)?.GetPreviewSource()?.Kind;
    }

    /// <inheritdoc />
    public ObjectPreview? ReadPreview(Descriptor? descriptor, PreviewRequest<Document> request)
    {
        return (descriptor as IDescriptorPreviewer)?.GetPreviewSource() switch
        {
            ImageSource image => RevitImages.CreatePreview(image.Image, request.Limits.MaxWidthPixels, request.Limits.MaxHeightPixels),
            { } source when request is { Document: { } document, DocumentId: { } documentId } => source.ToContract(document, documentId, request.Quantities),
            _ => null
        };
    }

    /// <inheritdoc />
    /// <remarks>The shape of an element is the box around it.</remarks>
    public ShapeModel? ReadShape(Descriptor? descriptor, object value)
    {
        if (value is Element element)
        {
            return element.get_BoundingBox(null) is { } box ? RevitShapes.Convert(box) : null;
        }

        return (descriptor as IDescriptorPreviewer)?.GetPreviewSource() is { } source ? RevitShapes.Convert(source) : null;
    }
}

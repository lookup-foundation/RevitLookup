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
using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Backend.Inspection.Previews;

/// <summary>
///     Defines a contract that reads the drawings and the geometry of the objects.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal interface IRevitPreviews<TDocument> where TDocument : class
{
    /// <summary>
    ///     Returns the size of an image.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The numbers of pixels, or <see langword="null" /> if the object isn't an image.</returns>
    (int Width, int Height)? GetImageSize(object value);

    /// <summary>
    ///     Returns the kind of the drawing of an object.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <returns>The kind, or <see langword="null" /> if the object has no drawing.</returns>
    PreviewKind? GetPreviewKind(Descriptor? descriptor);

    /// <summary>
    ///     Reads the data of the drawing of an object.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <param name="request">The document, the units, and the limits of an image.</param>
    /// <returns>The data, or <see langword="null" /> if the object has no drawing.</returns>
    /// <remarks><see cref="ReadShape" /> returns the geometry for a drawing of <see cref="PreviewKind.Shape" />.</remarks>
    ObjectPreview? ReadPreview(Descriptor? descriptor, PreviewRequest<TDocument> request);

    /// <summary>
    ///     Copies the geometry that a drawing shows and that Revit can draw in its views.
    /// </summary>
    /// <param name="descriptor">The descriptor of the object, or <see langword="null" /> if it has none.</param>
    /// <param name="value">The object.</param>
    /// <returns>The copy, or <see langword="null" /> if the object has no geometry.</returns>
    ShapeModel? ReadShape(Descriptor? descriptor, object value);
}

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

using RevitLookup.Backend.Geometry.Shapes;

namespace RevitLookup.Backend.Geometry;

/// <summary>
///     Defines a contract that draws shapes in the views of Revit.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread calls the members.</remarks>
internal interface IRevitViews<TDocument> where TDocument : class
{
    /// <summary>
    ///     Finds the document whose views contain the shapes of a document.
    /// </summary>
    /// <param name="document">The document of an object.</param>
    /// <returns>The document, the active document if <paramref name="document" /> has no views, or <see langword="null" /> if no document is active.</returns>
    TDocument? FindViewDocument(TDocument document);

    /// <summary>
    ///     Adds a shape to the views of a document.
    /// </summary>
    /// <param name="document">The document with the views.</param>
    /// <param name="drawing">The layers of the shape.</param>
    /// <param name="styles">The color of each layer.</param>
    /// <returns>The shape. The caller disposes it.</returns>
    /// <remarks>The views contain the shape after the next <see cref="Refresh" />.</remarks>
    IViewShape Add(TDocument document, ShapeDrawing drawing, IReadOnlyList<LayerStyle> styles);

    /// <summary>
    ///     Draws the open views of a document again.
    /// </summary>
    /// <param name="document">The document with the views.</param>
    void Refresh(TDocument document);
}

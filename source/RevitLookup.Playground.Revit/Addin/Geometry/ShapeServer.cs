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

using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Geometry.Shapes;

namespace RevitLookup.Geometry.Rendering;

/// <summary>
///     Represents a shape in the views of the emulated Revit, which draw nothing.
/// </summary>
internal sealed class ShapeServer : IViewShape
{
    private ShapeServer(Document document, ShapeDrawing drawing, IReadOnlyList<LayerLook> looks)
    {
        Document = document;
        Drawing = drawing;
        Looks = looks;
    }

    /// <inheritdoc />
    public event EventHandler<Exception>? Failed;

    /// <summary>
    ///     Gets the document with the views.
    /// </summary>
    public Document Document { get; }

    /// <summary>
    ///     Gets the layers of the shape.
    /// </summary>
    public ShapeDrawing Drawing { get; private set; }

    /// <summary>
    ///     Gets the color of each layer.
    /// </summary>
    public IReadOnlyList<LayerLook> Looks { get; private set; }

    /// <summary>
    ///     Adds a shape to the views of a document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="drawing">The layers of the shape.</param>
    /// <param name="looks">The color of each layer.</param>
    /// <returns>The shape.</returns>
    public static ShapeServer Register(Document document, ShapeDrawing drawing, IReadOnlyList<LayerLook> looks)
    {
        var server = new ShapeServer(document, drawing, looks);
        document.m_proxy.Session.Shapes.Add(server);

        return server;
    }

    /// <inheritdoc />
    public void Update(ShapeDrawing drawing, IReadOnlyList<LayerLook> looks)
    {
        Drawing = drawing;
        Looks = looks;
    }

    /// <summary>
    ///     Reports a failure of the drawing and removes the shape from the views.
    /// </summary>
    public void Fail()
    {
        Dispose();
        Failed?.Invoke(this, new Autodesk.Revit.Exceptions.InvalidOperationException("The vertex buffer is invalid."));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Document.m_proxy.Session.Shapes.Remove(this);
    }
}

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
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Geometry.Rendering;

/// <summary>
///     Represents a shape in the views of the emulated Revit, which draw nothing.
/// </summary>
/// <param name="session">The session with the shapes.</param>
/// <param name="document">The document with the views.</param>
/// <param name="drawing">The layers of the shape.</param>
/// <param name="styles">The color of each layer.</param>
internal sealed class EmulatedViewShape(SampleSession session, Document document, ShapeDrawing drawing, IReadOnlyList<LayerStyle> styles) : IViewShape
{
    /// <inheritdoc />
    public event EventHandler<ShapeFailedEventArgs>? Failed;

    /// <summary>
    ///     Gets the document with the views.
    /// </summary>
    public Document Document => document;

    /// <summary>
    ///     Gets the layers of the shape.
    /// </summary>
    public ShapeDrawing Drawing { get; private set; } = drawing;

    /// <summary>
    ///     Gets the color of each layer.
    /// </summary>
    public IReadOnlyList<LayerStyle> Styles { get; private set; } = styles;

    /// <inheritdoc />
    public void Update(ShapeDrawing drawing, IReadOnlyList<LayerStyle> styles)
    {
        Drawing = drawing;
        Styles = styles;
    }

    /// <summary>
    ///     Reports a failure of the drawing and removes the shape from the views.
    /// </summary>
    public void Fail()
    {
        Dispose();
        Failed?.Invoke(this, new ShapeFailedEventArgs(new Autodesk.Revit.Exceptions.InvalidOperationException("The vertex buffer is invalid.")));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        session.Shapes.Remove(this);
    }
}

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
///     Defines a contract that represents a shape in the views of a document.
/// </summary>
/// <remarks>Only the Revit thread calls the members.</remarks>
internal interface IViewShape : IDisposable
{
    /// <summary>
    ///     An event that is raised when Revit can't draw the shape.
    /// </summary>
    /// <remarks>
    ///     The thread that draws the view raises the event once.
    ///     The views don't contain the shape after the failure.
    ///     A subscriber can't call the Revit API.
    /// </remarks>
    event EventHandler<ShapeFailedEventArgs>? Failed;

    /// <summary>
    ///     Changes the shape.
    /// </summary>
    /// <param name="drawing">The layers of the shape. The buffers of the same drawing remain valid.</param>
    /// <param name="styles">The color of each layer.</param>
    /// <remarks>The views contain the change after the next <see cref="IRevitViews{TDocument}.Refresh" />.</remarks>
    void Update(ShapeDrawing drawing, IReadOnlyList<LayerStyle> styles);
}

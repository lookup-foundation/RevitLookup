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
///     Represents the views of the emulated Revit.
/// </summary>
/// <param name="session">The session with the open documents.</param>
internal sealed class EmulatedViews(SampleSession session) : IRevitViews<Document>
{
    /// <inheritdoc />
    public Document? FindViewDocument(Document document)
    {
        return document.IsLinked ? session.ActiveDocument?.Object : document;
    }

    /// <inheritdoc />
    public IViewShape Add(Document document, ShapeDrawing drawing, IReadOnlyList<LayerStyle> styles)
    {
        var shape = new EmulatedViewShape(session, document, drawing, styles);
        session.Shapes.Add(shape);

        return shape;
    }

    /// <inheritdoc />
    public void Refresh(Document document)
    {
        session.DrawShapes(document);
    }
}

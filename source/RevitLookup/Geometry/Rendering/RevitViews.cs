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

using Autodesk.Revit.UI;
using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Sessions;

namespace RevitLookup.Geometry.Rendering;

/// <summary>
///     Represents the views of this Revit.
/// </summary>
/// <param name="session">The session with the open documents.</param>
internal sealed class RevitViews(RevitSession session) : IRevitViews<Document>
{
    /// <inheritdoc />
    /// <remarks>A link and a family that an add-in edits have no views, because a person didn't open them.</remarks>
    public Document? FindViewDocument(Document document)
    {
        return session.GetOpenDocuments().Contains(document) ? document : RevitContext.ActiveDocument;
    }

    /// <inheritdoc />
    public IViewShape Add(Document document, ShapeDrawing drawing, IReadOnlyList<LayerStyle> styles)
    {
        return ShapeServer.Register(document, drawing, styles);
    }

    /// <inheritdoc />
    public void Refresh(Document document)
    {
        using var uiDocument = new UIDocument(document);
        uiDocument.UpdateAllOpenViews();
    }
}

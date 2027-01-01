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
using RevitLookup.Backend.Tests.Inspection.Model;

namespace RevitLookup.Backend.Tests.Geometry;

/// <summary>
///     Represents the views of a Revit without a window.
/// </summary>
internal sealed class FakeRevitViews : IRevitViews<SampleDocument>
{
    /// <summary>
    ///     Gets the shapes in the views.
    /// </summary>
    public List<FakeViewShape> Shapes { get; } = [];

    /// <summary>
    ///     Gets the identifiers of the documents whose views were drawn again.
    /// </summary>
    public List<string> RefreshedDocumentIds { get; } = [];

    /// <summary>
    ///     Gets the documents without views, for example the links, with the documents whose views contain them.
    /// </summary>
    public Dictionary<SampleDocument, SampleDocument?> ViewDocuments { get; } = [];

    /// <inheritdoc />
    public SampleDocument? FindViewDocument(SampleDocument document)
    {
        return ViewDocuments.TryGetValue(document, out var viewDocument) ? viewDocument : document;
    }

    /// <inheritdoc />
    public IViewShape Add(SampleDocument document, ShapeDrawing drawing, IReadOnlyList<LayerStyle> styles)
    {
        var shape = new FakeViewShape(this, document, drawing, styles);
        Shapes.Add(shape);

        return shape;
    }

    /// <inheritdoc />
    public void Refresh(SampleDocument document)
    {
        ObjectDisposedException.ThrowIf(!document.IsOpen, document);
        RefreshedDocumentIds.Add(document.Id);
    }
}

/// <summary>
///     Represents a shape in the views of a Revit without a window.
/// </summary>
/// <param name="views">The views.</param>
/// <param name="document">The document with the views.</param>
/// <param name="drawing">The layers of the shape.</param>
/// <param name="styles">The color of each layer.</param>
internal sealed class FakeViewShape(FakeRevitViews views, SampleDocument document, ShapeDrawing drawing, IReadOnlyList<LayerStyle> styles) : IViewShape
{
    /// <inheritdoc />
    public event EventHandler<ShapeFailedEventArgs>? Failed;

    /// <summary>
    ///     Gets the document with the views.
    /// </summary>
    public SampleDocument Document => document;

    /// <summary>
    ///     Gets the layers of the shape.
    /// </summary>
    public ShapeDrawing Drawing { get; private set; } = drawing;

    /// <summary>
    ///     Gets the color of each layer.
    /// </summary>
    public IReadOnlyList<LayerStyle> Styles { get; private set; } = styles;

    /// <inheritdoc />
    public void Update(ShapeDrawing changedDrawing, IReadOnlyList<LayerStyle> changedStyles)
    {
        Drawing = changedDrawing;
        Styles = changedStyles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        views.Shapes.Remove(this);
    }

    /// <summary>
    ///     Reports a failure as the thread that draws a view does.
    /// </summary>
    /// <param name="exception">The failure.</param>
    public void Fail(Exception exception)
    {
        Failed?.Invoke(this, new ShapeFailedEventArgs(exception));
    }
}

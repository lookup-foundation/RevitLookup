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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Playground.Inspection;
using RevitLookup.Playground.Model.Geometry;
using RevitLookup.Playground.Sessions;

namespace RevitLookup.Playground.Geometry;

/// <summary>
///     Represents the shapes in the views of the emulated Revit.
/// </summary>
internal sealed class EmulatedGeometry : IGeometry
{
    private readonly OpenObjects _objects;
    private readonly RequestQueue _queue;
    private readonly EmulatedRevit _revit;
    private readonly List<EmulatedShape> _shapes = [];
    private int _lastShapeNumber;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedGeometry" /> class.
    /// </summary>
    /// <param name="revit">The Revit with the document.</param>
    /// <param name="queue">The queue of the requests.</param>
    /// <param name="objects">The open objects.</param>
    public EmulatedGeometry(EmulatedRevit revit, RequestQueue queue, OpenObjects objects)
    {
        _revit = revit;
        _queue = queue;
        _objects = objects;

        revit.StateChanged += (_, _) => OnRevitStateChanged();
        revit.TransactionCommitted += (_, _) => RemoveMissingObjects();
        objects.Cleared += (_, _) => _shapes.Clear();
    }

    /// <inheritdoc />
    public event EventHandler<GeometryState>? Changed;

    /// <summary>
    ///     Gets the last look of each visible shape by its identifier.
    /// </summary>
    public IReadOnlyDictionary<string, ShapeStyle> VisibleStyles => _shapes.Where(static shape => shape.ErrorMessage is null).ToDictionary(static shape => shape.Id, static shape => shape.Style);

    /// <inheritdoc />
    public Task<DrawShapeResult> DrawAsync(DrawShapeRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() => Draw(request), cancellationToken);
    }

    /// <inheritdoc />
    public Task HideAsync(HideShapesRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() => Remove(shape => request.ShapeIds.Contains(shape.Id)), cancellationToken);
    }

    private DrawShapeResult Draw(DrawShapeRequest request)
    {
        // The identifier of a shape is valid after the release of the object
        var shape = _shapes.Find(shape => shape.Object.Id == request.ObjectId);
        if (shape is null)
        {
            var openObject = _objects.Get(request.ObjectId, _revit.Session.Document);
            if (openObject.Item.Shape is not { } sampleShape || _revit.Session.Document is null)
            {
                throw new ContractException(new NotFoundError { MissingPart = request.ObjectId });
            }

            shape = _shapes.Find(shape => shape.Object.IsSame(openObject)) ?? new EmulatedShape($"s:{++_lastShapeNumber}", openObject, sampleShape, openObject.Document?.Id ?? _revit.Session.Document.Id, request.Style);
        }

        var isVisible = _shapes.Contains(shape) && shape.ErrorMessage is null;
        shape.Style = request.Style;
        if (!isVisible)
        {
            Show(shape);
        }

        return new DrawShapeResult { ShapeId = shape.Id };
    }

    private void Show(EmulatedShape shape)
    {
        shape.ErrorMessage = null;
        if (!_shapes.Contains(shape))
        {
            _shapes.Add(shape);
        }

        RaiseChanged();
        FailShapes();
    }

    private void OnRevitStateChanged()
    {
        RemoveMissingObjects();
        FailShapes();
    }

    private void FailShapes()
    {
        if (!_revit.ShouldFailDrawing || _shapes.TrueForAll(static shape => shape.ErrorMessage is not null))
        {
            return;
        }

        foreach (var shape in _shapes)
        {
            shape.ErrorMessage ??= "The vertex buffer is invalid.";
        }

        RaiseChanged();
    }

    private void RemoveMissingObjects()
    {
        Remove(shape => !shape.Object.Exists(_revit.Session.Document));
    }

    private int Remove(Predicate<EmulatedShape> match)
    {
        var count = _shapes.RemoveAll(match);
        if (count > 0)
        {
            RaiseChanged();
        }

        return count;
    }

    private void RaiseChanged()
    {
        Changed?.Invoke(this, new GeometryState
        {
            Shapes = _shapes.ConvertAll(static shape => new DrawnShape
            {
                ShapeId = shape.Id,
                ObjectId = shape.Object.Id,
                ShapeKind = shape.Shape.Kind,
                DocumentId = shape.DocumentId,
                Path = shape.Object.Path,
                ErrorMessage = shape.ErrorMessage
            })
        });
    }

    private sealed class EmulatedShape(string id, OpenObject openObject, SampleShape shape, string documentId, ShapeStyle style)
    {
        public string Id => id;

        public OpenObject Object => openObject;

        public SampleShape Shape => shape;

        public string DocumentId => documentId;

        public ShapeStyle Style { get; set; } = style;

        public string? ErrorMessage { get; set; }
    }
}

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
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Geometry;

/// <summary>
///     Represents the shapes in the views of the emulated Revit.
/// </summary>
internal sealed class EmulatedGeometry : IGeometry
{
    private readonly OpenObjects<Document> _objects;
    private readonly RevitQueue _queue;
    private readonly EmulatedRevit _revit;
    private readonly List<EmulatedShape> _shapes = [];
    private int _lastShapeNumber;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedGeometry" /> class.
    /// </summary>
    /// <param name="revit">The Revit with the document.</param>
    /// <param name="queue">The queue of the requests.</param>
    /// <param name="objects">The open objects.</param>
    /// <param name="session">The session of the window.</param>
    public EmulatedGeometry(EmulatedRevit revit, RevitQueue queue, OpenObjects<Document> objects, EmulatedSession session)
    {
        _revit = revit;
        _queue = queue;
        _objects = objects;

        revit.StateChanged += (_, _) => OnRevitStateChanged();
        session.Initialized += (_, _) => _shapes.Clear();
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
        return _queue.RunAsync(() =>
        {
            Remove(shape => request.ShapeIds.Contains(shape.Id));

            return request;
        }, cancellationToken);
    }

    private DrawShapeResult Draw(DrawShapeRequest request)
    {
        // The identifier of a shape is valid after the release of the object
        var shape = _shapes.Find(shape => shape.ObjectId == request.ObjectId) ?? OpenShape(request);
        var isVisible = _shapes.Contains(shape) && shape.ErrorMessage is null;
        shape.Style = request.Style;
        if (!isVisible)
        {
            Show(shape);
        }

        return new DrawShapeResult { ShapeId = shape.Id };
    }

    private EmulatedShape OpenShape(DrawShapeRequest request)
    {
        var source = _objects.Registry.Resolve(request.ObjectId);

        if (_revit.Session.Document is not { } viewDocument || _objects.Model.ReadShape(_objects.Composer.ReadObject(source.Value, source.Document).Descriptor, source.Value) is not { } model)
        {
            throw new ContractException(new NotFoundError { MissingPart = request.ObjectId });
        }

        return _shapes.Find(shape => shape.Source.Path == source.Path && shape.Source.Document == source.Document) ?? new EmulatedShape($"s:{++_lastShapeNumber}", request.ObjectId, source, _objects.Describe(request.ObjectId, source).Name, model, viewDocument) { Style = request.Style };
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
        Remove(shape => shape.ViewDocument.IsClosed);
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

    private void Remove(Predicate<EmulatedShape> match)
    {
        var count = _shapes.RemoveAll(match);
        if (count > 0)
        {
            RaiseChanged();
        }
    }

    private void RaiseChanged()
    {
        Changed?.Invoke(this, new GeometryState
        {
            Shapes = _shapes.ConvertAll(static shape => new DrawnShape
            {
                ShapeId = shape.Id,
                ObjectId = shape.ObjectId,
                ShapeKind = shape.Model.Kind,
                DocumentId = shape.Source.Document?.m_proxy.Id ?? shape.ViewDocument.Id,
                Path = shape.Source.Path,
                Name = shape.Name,
                ErrorMessage = shape.ErrorMessage
            })
        });
    }

    private sealed class EmulatedShape(string id, string objectId, InspectedSource<Document> source, string name, ShapeModel model, SampleDocument viewDocument)
    {
        public string Id => id;

        public string ObjectId => objectId;

        public InspectedSource<Document> Source => source;

        public string Name => name;

        public ShapeModel Model => model;

        public SampleDocument ViewDocument => viewDocument;

        public required ShapeStyle Style { get; set; }

        public string? ErrorMessage { get; set; }
    }
}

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

using Microsoft.Extensions.Logging;
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Previews;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Backend.Geometry;

/// <summary>
///     Represents the shapes that one client draws in the views of Revit.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Only the Revit thread reads and changes the list of the shapes.</remarks>
internal sealed partial class RevitGeometry<TDocument> : IGeometry, IDisposable where TDocument : class
{
    private readonly ObjectDescriber<TDocument> _describer;
    private readonly IRevitDocuments<TDocument> _documents;
    private readonly ILogger _logger;
    private readonly OpenObjects<TDocument> _objects;
    private readonly IRevitPreviews<TDocument> _previews;
    private readonly List<ObjectShape> _shapes = [];
    private readonly IRevitViews<TDocument> _views;

    private int _lastShapeNumber;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitGeometry{TDocument}" /> class.
    /// </summary>
    /// <param name="objects">The objects that the client opened.</param>
    /// <param name="describer">The describer of the objects with a shape.</param>
    /// <param name="documents">The documents of Revit.</param>
    /// <param name="previews">The geometry of the objects.</param>
    /// <param name="views">The views of Revit.</param>
    /// <param name="logger">The logger of the failures.</param>
    public RevitGeometry(OpenObjects<TDocument> objects, ObjectDescriber<TDocument> describer, IRevitDocuments<TDocument> documents, IRevitPreviews<TDocument> previews, IRevitViews<TDocument> views, ILogger<RevitGeometry<TDocument>> logger)
    {
        _objects = objects;
        _describer = describer;
        _documents = documents;
        _previews = previews;
        _views = views;
        _logger = logger;
        _documents.DocumentClosed += OnDocumentsDocumentClosed;
    }

    /// <inheritdoc />
    /// <remarks>The Revit thread raises the event.</remarks>
    public event EventHandler<GeometryState>? Changed;

    /// <inheritdoc />
    public Task<DrawShapeResult> DrawAsync(DrawShapeRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync([request.ObjectId], _ => Draw(request), cancellationToken);
    }

    /// <inheritdoc />
    public Task HideAsync(HideShapesRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(_ => Hide(shape => request.ShapeIds.Contains(shape.Id)), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>The views of Revit don't contain the shapes of a client without a connection.</remarks>
    public void Dispose()
    {
        _documents.DocumentClosed -= OnDocumentsDocumentClosed;
        _ = RunLaterAsync(() => Hide(static _ => true));
    }

    private IEnumerable<DrawShapeResult?> Draw(DrawShapeRequest request)
    {
        // The identifier of a shape is valid after the release of the object
        var openShape = _shapes.Find(shape => shape.ObjectId == request.ObjectId);
        var shape = openShape ?? OpenShape(request.ObjectId);

        _documents.EnsureOpen(shape.ViewDocument);

        var isChanged = openShape?.View is null;
        var sizes = ShapeSizes.FromStyle(request.Style);

        if (shape.Drawing is null || shape.Sizes != sizes)
        {
            shape.Drawing = ShapeDrawing.Create(shape.Model, sizes);
            shape.Sizes = sizes;
        }

        var looks = shape.Drawing.Layers.Select(layer => LayerLook.FromStyle(request.Style, layer)).ToArray();

        if (shape.View is not null)
        {
            shape.View.Update(shape.Drawing, looks);
        }
        else
        {
            shape.View = _views.Add(shape.ViewDocument, shape.Drawing, looks);
            shape.View.Failed += (view, exception) => OnShapeFailed(shape, view, exception);
            shape.ErrorMessage = null;
        }

        if (isChanged)
        {
            if (!_shapes.Contains(shape))
            {
                _shapes.Add(shape);
            }

            RaiseChanged();
        }

        _views.Refresh(shape.ViewDocument);

        yield return new DrawShapeResult { ShapeId = shape.Id };
    }

    private ObjectShape OpenShape(string objectId)
    {
        var source = _objects.Registry.Resolve(objectId);

        var descriptor = source.Document is null ? null : _objects.Composer.ReadObject(source.Value, source.Document).Descriptor;

        if (source.Document is not { } document || _views.FindViewDocument(document) is not { } viewDocument || _previews.ReadShape(descriptor, source.Value) is not { } model)
        {
            throw new ContractException(new NotFoundError { MissingPart = objectId });
        }

        var openShape = _shapes.Find(shape => shape.Path == source.Path && shape.Document.Equals(document));
        if (openShape is null)
        {
            return new ObjectShape($"s:{++_lastShapeNumber}", _describer.Describe(objectId, source), document, viewDocument, _documents.GetDocumentId(document), model);
        }

        // The model can change between two requests
        openShape.SetGeometry(model);

        return openShape;
    }

    private IEnumerable<object?> Hide(Predicate<ObjectShape> match)
    {
        var hiddenShapes = _shapes.FindAll(match);

        if (hiddenShapes.Count > 0)
        {
            _shapes.RemoveAll(hiddenShapes.Contains);
            Release(hiddenShapes);
            RaiseChanged();
        }

        yield return hiddenShapes;
    }

    private void Release(IReadOnlyList<ObjectShape> shapes)
    {
        foreach (var shape in shapes)
        {
            shape.View?.Dispose();
            shape.View = null;
        }

        foreach (var viewDocument in shapes.Select(static shape => shape.ViewDocument).Distinct().Where(_documents.IsOpen))
        {
            _views.Refresh(viewDocument);
        }
    }

    private void OnDocumentsDocumentClosed(object? sender, EventArgs eventArgs)
    {
        var closedShapes = _shapes.FindAll(shape => !_documents.IsOpen(shape.Document) || !_documents.IsOpen(shape.ViewDocument));

        if (closedShapes.Count > 0)
        {
            _shapes.RemoveAll(closedShapes.Contains);
            Release(closedShapes);
            RaiseChanged();
        }
    }

    private void OnShapeFailed(ObjectShape shape, object? view, Exception exception)
    {
        LogDrawingFailed(exception, shape.Path);

        // Revit doesn't permit the removal of a shape during the drawing of a view
        _ = RunLaterAsync(() => Fail(shape, view, exception.Message));
    }

    private IEnumerable<object?> Fail(ObjectShape shape, object? view, string message)
    {
        // A request can hide the shape or draw it again before the removal
        if (shape.View is not null && shape.View == view)
        {
            shape.ErrorMessage = message;
            Release([shape]);
            RaiseChanged();
        }

        yield return shape;
    }

    private async Task RunLaterAsync(Func<IEnumerable<object?>> createSteps)
    {
        while (true)
        {
            try
            {
                await _objects.RunAsync(_ => createSteps.Invoke(), CancellationToken.None).ConfigureAwait(false);

                return;
            }
            catch (ContractException exception) when (exception.Error is RequestTimeoutError)
            {
                // A dialog or a command of Revit is open, and the shape requires the next idle moment
            }
            catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException)
            {
                // The shapes disappear together with Revit
                return;
            }
            catch (Exception exception)
            {
                LogRemovalFailed(exception);

                return;
            }
        }
    }

    private void RaiseChanged()
    {
        Changed?.Invoke(this, new GeometryState { Shapes = _shapes.ConvertAll(static shape => shape.ToContract()) });
    }

    [LoggerMessage(LogLevel.Error, "Revit could not draw the object {Path}; the views don't contain it")]
    private partial void LogDrawingFailed(Exception exception, string path);

    [LoggerMessage(LogLevel.Error, "The shapes could not be removed from the views")]
    private partial void LogRemovalFailed(Exception exception);

    /// <summary>
    ///     Represents the shape of an object.
    /// </summary>
    private sealed class ObjectShape(string id, InspectedObject inspectedObject, TDocument document, TDocument viewDocument, string documentId, ShapeModel model)
    {
        /// <summary>
        ///     Gets the identifier of the shape.
        /// </summary>
        public string Id => id;

        /// <summary>
        ///     Gets the identifier of the object in the request that added the shape.
        /// </summary>
        public string ObjectId => inspectedObject.ObjectId;

        /// <summary>
        ///     Gets the path that opens the object.
        /// </summary>
        public string Path => inspectedObject.Path;

        /// <summary>
        ///     Gets the document of the object.
        /// </summary>
        public TDocument Document => document;

        /// <summary>
        ///     Gets the document whose views contain the shape.
        /// </summary>
        public TDocument ViewDocument => viewDocument;

        /// <summary>
        ///     Gets the geometry.
        /// </summary>
        public ShapeModel Model { get; private set; } = model;

        /// <summary>
        ///     Gets or sets the sizes of <see cref="Drawing" />.
        /// </summary>
        public ShapeSizes Sizes { get; set; }

        /// <summary>
        ///     Gets or sets the layers, or <see langword="null" /> before the first drawing.
        /// </summary>
        public ShapeDrawing? Drawing { get; set; }

        /// <summary>
        ///     Gets or sets the shape in the views, or <see langword="null" /> if the views don't contain it.
        /// </summary>
        public IViewShape? View { get; set; }

        /// <summary>
        ///     Gets or sets the message of the failure that hid the shape.
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        ///     Replaces the geometry.
        /// </summary>
        /// <param name="currentModel">The geometry.</param>
        public void SetGeometry(ShapeModel currentModel)
        {
            Model = currentModel;
            Drawing = null;
        }

        /// <summary>
        ///     Describes the shape for the client.
        /// </summary>
        /// <returns>The description.</returns>
        public DrawnShape ToContract()
        {
            return new DrawnShape
            {
                ShapeId = id,
                ObjectId = ObjectId,
                ShapeKind = Model.Kind,
                DocumentId = documentId,
                Path = Path,
                Name = inspectedObject.Name,
                ErrorMessage = ErrorMessage
            };
        }
    }
}

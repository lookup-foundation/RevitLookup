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
using RevitLookup.Playground.Model;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Sessions;

namespace RevitLookup.Playground.Geometry;

/// <summary>
///     Represents the shapes in the views of the emulated Revit.
/// </summary>
internal sealed class EmulatedGeometry : IGeometry
{
    private static readonly HashSet<string> GeometryTypes =
    [
        "Autodesk.Revit.DB.BoundingBoxXYZ",
        "Autodesk.Revit.DB.Edge",
        "Autodesk.Revit.DB.GeometryElement",
        "Autodesk.Revit.DB.Line",
        "Autodesk.Revit.DB.PlanarFace",
        "Autodesk.Revit.DB.Solid",
        "Autodesk.Revit.DB.XYZ"
    ];

    private readonly OpenObjects _objects;
    private readonly RequestQueue _queue;
    private readonly EmulatedRevit _revit;
    private readonly List<(string Id, OpenObject Object)> _shapes = [];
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

        revit.StateChanged += (_, _) => RemoveMissingObjects();
        revit.TransactionCommitted += (_, _) => RemoveMissingObjects();
        objects.Cleared += (_, _) => _shapes.Clear();
    }

    /// <inheritdoc />
    public event EventHandler<GeometryState>? Changed;

    /// <inheritdoc />
    public Task<DrawShapeResult> DrawAsync(DrawShapeRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() =>
        {
            var openObject = _objects.Get(request.ObjectId, _revit.Session.Document);
            if (!IsGeometry(openObject.Item) && (openObject.Item is not SampleElement element || BuildingLayout.GetFootprint(element) is null))
            {
                throw new ContractException(new NotFoundError { MissingPart = request.ObjectId });
            }

            var shapeId = _shapes.Find(shape => shape.Object.Id == openObject.Id).Id;
            if (shapeId is null)
            {
                shapeId = $"s:{++_lastShapeNumber}";
                _shapes.Add((shapeId, openObject));
                RaiseChanged();
            }

            return new DrawShapeResult { ShapeId = shapeId };
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task HideAsync(HideShapesRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() => Remove(shape => request.ShapeIds.Contains(shape.Id)), cancellationToken);
    }

    /// <summary>
    ///     Determines whether Revit draws an object that isn't an element.
    /// </summary>
    /// <param name="item">The object.</param>
    /// <returns><see langword="true" /> if the object is a face, an edge, a curve, a solid, a box, or a point; otherwise, <see langword="false" />.</returns>
    public static bool IsGeometry(SampleObject item)
    {
        return GeometryTypes.Contains(item.Type);
    }

    private void RemoveMissingObjects()
    {
        Remove(shape => !shape.Object.Exists(_revit.Session.Document));
    }

    private int Remove(Predicate<(string Id, OpenObject Object)> match)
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
        Changed?.Invoke(this, new GeometryState { Shapes = _shapes.ConvertAll(static shape => new DrawnShape { ShapeId = shape.Id, ObjectId = shape.Object.Id }) });
    }
}

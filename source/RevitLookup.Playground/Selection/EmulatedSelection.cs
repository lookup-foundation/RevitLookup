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
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Geometry;
using RevitLookup.Playground.Inspection;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Sessions;

namespace RevitLookup.Playground.Selection;

/// <summary>
///     Represents the selection in the emulated Revit.
/// </summary>
internal sealed class EmulatedSelection : ISelection
{
    private readonly OpenObjects _objects;
    private readonly RequestQueue _queue;
    private readonly ObjectReader _reader;
    private readonly EmulatedRevit _revit;
    private PendingPick? _pick;
    private IReadOnlyList<OpenObject> _selectedObjects = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedSelection" /> class.
    /// </summary>
    /// <param name="revit">The Revit with the document.</param>
    /// <param name="queue">The queue of the requests.</param>
    /// <param name="objects">The open objects.</param>
    /// <param name="reader">The reader of the objects.</param>
    public EmulatedSelection(EmulatedRevit revit, RequestQueue queue, OpenObjects objects, ObjectReader reader)
    {
        _revit = revit;
        _queue = queue;
        _objects = objects;
        _reader = reader;

        revit.StateChanged += OnRevitStateChanged;
        revit.TransactionCommitted += (_, _) => RemoveMissingObjects();
        objects.Cleared += OnObjectsCleared;
    }

    /// <inheritdoc />
    public event EventHandler<SelectionState>? Changed;

    /// <summary>
    ///     An event that is raised when a client starts a pick and when the pick ends.
    /// </summary>
    public event EventHandler? PickChanged;

    /// <summary>
    ///     Gets the kind of the object that Revit asks for, or <see langword="null" /> if no pick is active.
    /// </summary>
    public PickKind? ActivePickKind => _pick?.Kind;

    /// <summary>
    ///     Gets the selected elements.
    /// </summary>
    public IReadOnlyList<SampleElement> SelectedElements => _selectedObjects.Select(static selectedObject => selectedObject.Item).OfType<SampleElement>().ToArray();

    /// <inheritdoc />
    public Task SelectAsync(SelectObjectsRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() =>
        {
            var selectedObjects = request.ObjectIds.Select(id => _objects.Open(GetSelectableObject(id))).ToArray();
            Select(selectedObjects);

            return selectedObjects.Length;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task ShowAsync(ShowObjectsRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() => request.ObjectIds.Select(GetSelectableObject).ToArray(), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>The command of the pick blocks the other requests until a developer calls <see cref="CompletePick" />.</remarks>
    public async Task<PickObjectResult> PickAsync(PickObjectRequest request, CancellationToken cancellationToken)
    {
        var pick = await _queue.RunAsync(() => StartPick(request.PickKind), cancellationToken);

        await using (cancellationToken.Register(() => EndPick(pick, pickedObject: null)))
        {
            var pickedObject = await pick.Completion.Task;
            cancellationToken.ThrowIfCancellationRequested();

            return new PickObjectResult { ObjectId = pickedObject?.Id };
        }
    }

    /// <summary>
    ///     Selects elements as a person does in a view of Revit.
    /// </summary>
    /// <param name="elements">The elements.</param>
    public void Select(IEnumerable<SampleElement> elements)
    {
        _revit.Run(() =>
        {
            var selectedObjects = elements.Select(_objects.Open).ToArray();
            Select(selectedObjects);

            return selectedObjects.Length;
        });
    }

    /// <summary>
    ///     Picks an object as a person does in a view of Revit.
    /// </summary>
    /// <param name="kind">The kind of the object.</param>
    /// <returns>The first object of the kind, or <see langword="null" /> if the document has none.</returns>
    public OpenObject? Pick(PickKind kind)
    {
        return _revit.Run(() => CreatePickedObject(kind));
    }

    /// <summary>
    ///     Ends the active pick.
    /// </summary>
    /// <param name="isCanceled"><see langword="true" /> to cancel the pick; otherwise, <see langword="false" /> to pick an object of the requested kind.</param>
    public void CompletePick(bool isCanceled)
    {
        if (_pick is { } pick)
        {
            EndPick(pick, isCanceled ? null : Pick(pick.Kind));
        }
    }

    private void OnRevitStateChanged(object? sender, EventArgs eventArgs)
    {
        if (_pick is { } pick && !_revit.IsCommandActive)
        {
            EndPick(pick, pickedObject: null);
        }

        RemoveMissingObjects();
    }

    private void OnObjectsCleared(object? sender, EventArgs eventArgs)
    {
        if (_pick is { } pick)
        {
            EndPick(pick, pickedObject: null);
        }

        _selectedObjects = SelectedElements.Select(_objects.Open).ToArray();
    }

    private PendingPick StartPick(PickKind kind)
    {
        if (_revit.Session.Document is null)
        {
            throw new ContractException(new DocumentClosedError());
        }

        var pick = new PendingPick(kind, new TaskCompletionSource<OpenObject?>(TaskCreationOptions.RunContinuationsAsynchronously));
        _pick = pick;
        _revit.IsCommandActive = true;
        PickChanged?.Invoke(this, EventArgs.Empty);

        return pick;
    }

    private void EndPick(PendingPick pick, OpenObject? pickedObject)
    {
        if (Interlocked.CompareExchange(ref _pick, null, pick) == pick)
        {
            _revit.IsCommandActive = false;
            pick.Completion.SetResult(pickedObject);
            PickChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Opens the first object of a kind.
    /// </summary>
    private OpenObject? CreatePickedObject(PickKind kind)
    {
        if (_revit.Session.Document is not { } document || document.GetElements("Walls") is not [var wall, ..])
        {
            return null;
        }

        return kind switch
        {
            PickKind.Face => _reader.Open($"{wall.Id}.Geometry[0].GetEnumerator()[0].Faces[0]"),
            PickKind.Edge => _reader.Open($"{wall.Id}.Geometry[0].GetEnumerator()[0].Edges[0]"),
            PickKind.Point => _reader.Open($"{wall.Id}.Location.Curve.GetEndPoint()[0]"),
            PickKind.SubElement => _objects.Open(document.GetOpenings(wall).FirstOrDefault() ?? wall),
            PickKind.LinkedElement => document.GetElements("RVT Links") is [var link, ..] ? _objects.Open(link) : null,
            _ => null
        };
    }

    private OpenObject GetSelectableObject(string id)
    {
        var openObject = _objects.Get(id, _revit.Session.Document);
        var canSelect = openObject.Item is SampleElement
                        || (openObject.Element is not null && EmulatedSession.GetCapabilities(_revit.Session.RevitVersion).Contains(RevitCapability.GeometrySelection) && EmulatedGeometry.IsGeometry(openObject.Item));

        return canSelect ? openObject : throw new ContractException(new NotFoundError { MissingPart = id });
    }

    private void Select(IReadOnlyList<OpenObject> selectedObjects)
    {
        if (_selectedObjects.Count != selectedObjects.Count || !_selectedObjects.Zip(selectedObjects).All(static pair => pair.First.IsSame(pair.Second)))
        {
            _selectedObjects = selectedObjects;
            Changed?.Invoke(this, new SelectionState { ObjectIds = selectedObjects.Select(static selectedObject => selectedObject.Id).ToArray() });
        }
    }

    private void RemoveMissingObjects()
    {
        Select(_selectedObjects.Where(selectedObject => selectedObject.Exists(_revit.Session.Document)).ToArray());
    }

    private sealed record PendingPick(PickKind Kind, TaskCompletionSource<OpenObject?> Completion);
}

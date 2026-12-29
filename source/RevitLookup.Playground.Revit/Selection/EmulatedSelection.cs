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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Descriptors.Geometry;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Selection;

/// <summary>
///     Represents the selection in the emulated Revit.
/// </summary>
internal sealed class EmulatedSelection : ISelection
{
    private readonly OpenObjects<Document> _objects;
    private readonly RevitQueue _queue;
    private readonly EmulatedRevit _revit;
    private PendingPick? _pick;
    private IReadOnlyList<SelectedObject> _selectedObjects = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedSelection" /> class.
    /// </summary>
    /// <param name="revit">The Revit with the document.</param>
    /// <param name="queue">The queue of the requests.</param>
    /// <param name="objects">The open objects.</param>
    /// <param name="session">The session of the window.</param>
    public EmulatedSelection(EmulatedRevit revit, RevitQueue queue, OpenObjects<Document> objects, EmulatedSession session)
    {
        _revit = revit;
        _queue = queue;
        _objects = objects;

        revit.StateChanged += OnRevitStateChanged;
        revit.TransactionCommitted += (_, _) => RemoveMissingObjects();
        revit.Session.ReferencesSelected += (_, references) => Select([.. references.Select(CreateSource)]);
        session.Initialized += OnSessionInitialized;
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
    public IReadOnlyList<SampleElement> SelectedElements => _selectedObjects.Select(static selectedObject => selectedObject.Source.Value).OfType<Element>().Select(static element => element.m_proxy).ToArray();

    /// <inheritdoc />
    public Task SelectAsync(SelectObjectsRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() =>
        {
            Select([.. request.ObjectIds.Select(GetSelectableObject)]);

            return request;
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

            return new PickObjectResult { ObjectId = pickedObject is null ? null : _objects.Registry.Add(pickedObject) };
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
            Select([.. elements.Select(CreateSource)]);

            return true;
        });
    }

    /// <summary>
    ///     Picks an object as a person does in a view of Revit.
    /// </summary>
    /// <param name="kind">The kind of the object.</param>
    /// <returns>The first object of the kind, or <see langword="null" /> if the document has none.</returns>
    public InspectedSource<Document>? Pick(PickKind kind)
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

    private void OnSessionInitialized(object? sender, EventArgs eventArgs)
    {
        if (_pick is { } pick)
        {
            EndPick(pick, pickedObject: null);
        }
    }

    private PendingPick StartPick(PickKind kind)
    {
        if (_revit.Session.Document is null)
        {
            throw new ContractException(new DocumentClosedError());
        }

        var pick = new PendingPick(kind, new TaskCompletionSource<InspectedSource<Document>?>(TaskCreationOptions.RunContinuationsAsynchronously));
        _pick = pick;
        _revit.IsCommandActive = true;
        PickChanged?.Invoke(this, EventArgs.Empty);

        return pick;
    }

    private void EndPick(PendingPick pick, InspectedSource<Document>? pickedObject)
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
    private InspectedSource<Document>? CreatePickedObject(PickKind kind)
    {
        if (_revit.Session.Document is not { } document || document.GetElements("Walls") is not [var wall, ..])
        {
            return null;
        }

        return kind switch
        {
            PickKind.Face => Find($"{wall.Id}.Geometry[0][0].Faces[0]"),
            PickKind.Edge => Find($"{wall.Id}.Geometry[0][0].Edges[0]"),
            PickKind.Point => Find($"{wall.Id}.Location.Curve.GetEndPoint()[0]"),
            PickKind.SubElement => CreateSource(document.GetOpenings(wall).FirstOrDefault() ?? wall),
            PickKind.LinkedElement => document.GetElements("RVT Links") is [var link, ..] ? CreateSource(document.GetLinkedDocument(link).Walls[0]) : null,
            _ => null
        };

        InspectedSource<Document>? Find(string path)
        {
            return _objects.Find(path, document.Id).Last();
        }
    }

    private InspectedSource<Document> CreateSource(SampleElement element)
    {
        return _objects.CreateSource(element.Object, element.Document.Object);
    }

    private InspectedSource<Document> CreateSource(Reference reference)
    {
        var source = CreateSource(reference.m_proxy.Element);

        return reference.m_proxy.Geometry is { } geometry ? new InspectedSource<Document>(geometry, source.Document, $"{source.Path}.{nameof(Element.GetGeometryObjectFromReference)}()") : source;
    }

    private InspectedSource<Document> GetSelectableObject(string id)
    {
        var source = _objects.Registry.Resolve(id);
        var canSelectGeometry = EmulatedSession.GetCapabilities(_revit.Session.RevitVersion).Contains(RevitCapability.GeometrySelection);

        return source.Value is Element || (canSelectGeometry && GeometryReferences.Find(source.Value).Count > 0) ? source : throw new ContractException(new NotFoundError { MissingPart = id });
    }

    private void Select(IReadOnlyList<InspectedSource<Document>> sources)
    {
        if (!sources.Select(GetKey).SequenceEqual(_selectedObjects.Select(static selectedObject => selectedObject.Key)))
        {
            ReplaceSelection([.. sources.Select(source => new SelectedObject(_objects.Registry.Add(source), GetKey(source), source))]);
        }
    }

    private void RemoveMissingObjects()
    {
        var existingObjects = _selectedObjects.Where(selectedObject => selectedObject.Source.Document is { IsValidObject: true } && _objects.Model.IsValid(selectedObject.Source.Value)).ToArray();

        if (existingObjects.Length < _selectedObjects.Count)
        {
            ReplaceSelection(existingObjects);
        }
    }

    private void ReplaceSelection(IReadOnlyList<SelectedObject> selectedObjects)
    {
        _selectedObjects = selectedObjects;
        Changed?.Invoke(this, new SelectionState { ObjectIds = selectedObjects.Select(static selectedObject => selectedObject.Id).ToArray() });
    }

    private string GetKey(InspectedSource<Document> source)
    {
        return _objects.Model.GetIdentity(source.Value, source.Document) ?? $"{source.Document?.m_proxy.Id}/{source.Path}";
    }

    private sealed record PendingPick(PickKind Kind, TaskCompletionSource<InspectedSource<Document>?> Completion);

    private sealed record SelectedObject(string Id, string Key, InspectedSource<Document> Source);
}

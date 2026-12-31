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

using System.Collections.Concurrent;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Selection;

namespace RevitLookup.Backend.Selection;

/// <summary>
///     Represents the selection in Revit for one client.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal sealed class RevitSelection<TDocument> : ISelection, IDisposable where TDocument : class
{
    private readonly IRevitDocuments<TDocument> _documents;

    /// <summary>
    ///     The cancellation of the last read selection of each document.
    /// </summary>
    private readonly ConcurrentDictionary<string, CancellationTokenSource> _lastChanges = [];

    private readonly OpenObjects<TDocument> _objects;
    private readonly ObjectPicker<TDocument> _picker;
    private readonly IRevitSelection<TDocument> _selection;

    /// <summary>
    ///     The objects that the current request selects in one document.
    /// </summary>
    private IReadOnlyList<InspectedSource<TDocument>> _sentSources = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitSelection{TDocument}" /> class.
    /// </summary>
    /// <param name="objects">The open objects of the client.</param>
    /// <param name="documents">The documents of Revit.</param>
    /// <param name="selection">The selection in the window of Revit.</param>
    /// <param name="picker">The picks in the active view.</param>
    public RevitSelection(OpenObjects<TDocument> objects, IRevitDocuments<TDocument> documents, IRevitSelection<TDocument> selection, ObjectPicker<TDocument> picker)
    {
        _objects = objects;
        _documents = documents;
        _selection = selection;
        _picker = picker;
        _selection.Changed += OnSelectionChanged;
    }

    /// <inheritdoc />
    /// <remarks>
    ///     <para>The thread pool raises the event. If the selection of a document changes again before Revit reads the selected objects, the event contains only the last selection of this document.</para>
    ///     <para>After a request of this client, the event of each document contains the objects that the request selected in it, with their paths. The path of a face, an edge, or a curve that a reference returns differs from the path in the request.</para>
    /// </remarks>
    public event EventHandler<SelectionState>? Changed;

    /// <inheritdoc />
    /// <remarks>If the list is empty, Revit clears the selection of the active document.</remarks>
    public Task SelectAsync(SelectObjectsRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(request.ObjectIds, _ => Apply(request.ObjectIds, static _ => true, _selection.Select), cancellationToken);
    }

    /// <inheritdoc />
    public Task ShowAsync(ShowObjectsRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(request.ObjectIds, _ => Apply(request.ObjectIds, _selection.CanShow, _selection.Show), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>Other requests wait until the pick ends.</remarks>
    public async Task<PickObjectResult> PickAsync(PickObjectRequest request, CancellationToken cancellationToken)
    {
        if (request.PickKind is PickKind.UnknownFutureValue)
        {
            throw new ContractException(new NotFoundError { MissingPart = nameof(PickObjectRequest.PickKind) });
        }

        if (await _picker.PickAsync(request.PickKind, cancellationToken).ConfigureAwait(false) is not { } picked)
        {
            return new PickObjectResult();
        }

        return await _objects.RunAsync(batch => Open(picked, batch), cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _selection.Changed -= OnSelectionChanged;

        foreach (var change in _lastChanges.Values)
        {
            change.Cancel();
        }
    }

    private void OnSelectionChanged(object? sender, SelectedReferences<TDocument> selection)
    {
        var documentId = _documents.GetDocumentId(selection.Document);
        var change = new CancellationTokenSource();

        if (_lastChanges.TryGetValue(documentId, out var previousChange))
        {
            previousChange.Cancel();
        }

        _lastChanges[documentId] = change;
        _ = RaiseChangedAsync(documentId, selection, _sentSources, change.Token);
    }

    private async Task RaiseChangedAsync(string documentId, SelectedReferences<TDocument> selection, IReadOnlyList<InspectedSource<TDocument>> sentSources, CancellationToken cancellationToken)
    {
        try
        {
            var state = await _objects.RunFirstAsync(batch => sentSources.Count > 0 ? Open(documentId, sentSources, batch) : Read(documentId, selection, batch), cancellationToken).ConfigureAwait(false);
            Changed?.Invoke(this, state);
        }
        catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException or ContractException)
        {
            // A later selection, the end of Revit, or a closed document replaced the selection
        }
    }

    private IEnumerable<PickObjectResult?> Open(InspectedSource<TDocument> source, ObjectBatch<TDocument> batch)
    {
        _objects.Registry.EnsureExists(source);

        yield return new PickObjectResult { ObjectId = batch.Add(source) };
    }

    private IEnumerable<SelectionState?> Open(string documentId, IReadOnlyList<InspectedSource<TDocument>> sources, ObjectBatch<TDocument> batch)
    {
        foreach (var source in sources)
        {
            _objects.Registry.EnsureExists(source);
        }

        yield return new SelectionState { DocumentId = documentId, ObjectIds = [..sources.Select(batch.Add)] };
    }

    private IEnumerable<SelectionState?> Read(string documentId, SelectedReferences<TDocument> selection, ObjectBatch<TDocument> batch)
    {
        var objectIds = new List<string>(selection.References.Count);

        foreach (var reference in selection.References)
        {
            _documents.EnsureOpen(selection.Document);

            if (_selection.FindObject(selection.Document, reference) is { } source)
            {
                objectIds.Add(batch.Add(source));
            }

            yield return null;
        }

        yield return new SelectionState { DocumentId = documentId, ObjectIds = objectIds };
    }

    /// <summary>
    ///     Changes the selection of each document of the objects.
    /// </summary>
    /// <returns>The steps of the request. The last step returns the identifiers of the objects.</returns>
    /// <exception cref="ContractException">Revit can't select or show one of the objects. The selection doesn't change.</exception>
    private IEnumerable<IReadOnlyList<string>?> Apply(IReadOnlyList<string> objectIds, Func<InspectedSource<TDocument>, bool> canApply, Action<SelectedReferences<TDocument>> apply)
    {
        var selections = new List<(InspectedSource<TDocument> Source, SelectedReferences<TDocument> References)>();

        foreach (var objectId in objectIds)
        {
            var source = _objects.Registry.Resolve(objectId);
            var references = canApply.Invoke(source) ? _selection.FindReferences(source) : null;
            selections.Add((source, references ?? throw new ContractException(new NotFoundError { MissingPart = objectId })));
            yield return null;
        }

        if (objectIds.Count == 0 && _documents.ActiveDocument is { } activeDocument)
        {
            apply.Invoke(new SelectedReferences<TDocument>(activeDocument, []));
        }

        try
        {
            foreach (var documentSelections in selections.GroupBy(static selection => selection.References.Document))
            {
                _documents.EnsureOpen(documentSelections.Key);
                _sentSources = [..documentSelections.Select(static selection => selection.Source)];
                apply.Invoke(new SelectedReferences<TDocument>(documentSelections.Key, [..documentSelections.SelectMany(static selection => selection.References.References)]));
            }
        }
        finally
        {
            _sentSources = [];
        }

        yield return objectIds;
    }
}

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

using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Explorer.OpenRows;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Opens the objects that a person selects or picks in Revit.
/// </summary>
internal sealed partial class RevitSelectionTracker : ObservableObject, IDisposable
{
    private readonly WindowDocument _document;
    private readonly LevelLoader _loader;
    private readonly ObjectNavigator _navigator;
    private readonly OpenObjectPath _objectPath;
    private readonly RevitRequests _requests;
    private readonly RequestRunner _runner;
    private readonly ExplorerSection _section;
    private readonly ISelection _selection;
    private readonly RevitSession _session;

    /// <summary>
    ///     A value indicating whether the section reads the selection when the window becomes visible or receives a document.
    /// </summary>
    private bool _isSelectionPending;

    /// <summary>
    ///     The objects of the last selection that this window sent to Revit.
    /// </summary>
    private IReadOnlyList<InspectedObject> _sentObjects = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitSelectionTracker" /> class.
    /// </summary>
    /// <param name="section">The section with the tree.</param>
    /// <param name="document">The document of the window.</param>
    /// <param name="session">The session with the selection of Revit.</param>
    /// <param name="selection">The contract that picks an object in Revit.</param>
    /// <param name="requests">The requests of the tree.</param>
    /// <param name="runner">The runner of the requests, which shows their errors.</param>
    /// <param name="objectPath">The open objects.</param>
    /// <param name="loader">The loading of the rows with the visibility of the window.</param>
    /// <param name="navigator">The navigator that replaces the open objects.</param>
    public RevitSelectionTracker([FromKeyedServices] ExplorerSection section, WindowDocument document, RevitSession session, ISelection selection, [FromKeyedServices] RevitRequests requests, [FromKeyedServices] RequestRunner runner, [FromKeyedServices] OpenObjectPath objectPath, [FromKeyedServices] LevelLoader loader, [FromKeyedServices] ObjectNavigator navigator)
    {
        _section = section;
        _document = document;
        _session = session;
        _selection = selection;
        _requests = requests;
        _runner = runner;
        _objectPath = objectPath;
        _loader = loader;
        _navigator = navigator;

        if (HasSelection)
        {
            session.SelectionChanged += OnSessionSelectionChanged;
        }
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the section shows each new selection in the document of the window.
    /// </summary>
    [ObservableProperty]
    public partial bool IsFollowing { get; set; } = true;

    /// <summary>
    ///     Gets the kind of the object that a person picks in Revit, or <see langword="null" /> if no pick is active.
    /// </summary>
    [ObservableProperty]
    public partial PickKind? ActivePick { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the section follows the selection of Revit and starts a pick.
    /// </summary>
    public bool HasSelection => _section.HasDocuments && _session.HasCapability(RevitCapability.UserInterface);

    /// <summary>
    ///     Gets the task that opens the last selection that Revit reported, or <see langword="null" /> if the section opened none.
    /// </summary>
    public Task? OpenSelectionTask { get; private set; }

    /// <summary>
    ///     Waits until a person picks an object in Revit and opens it. A canceled pick preserves the open objects.
    /// </summary>
    /// <param name="pickKind">The kind of the object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task PickAsync(PickKind pickKind, CancellationToken cancellationToken)
    {
        ActivePick = pickKind;

        await _runner.RunAsync(async token =>
        {
            var result = await _requests.SendAsync(requestToken => _selection.PickAsync(new PickObjectRequest { PickKind = pickKind }, requestToken), token);

            if (result.ObjectId is { } objectId)
            {
                _ = _navigator.OpenAsync([objectId]);
            }
        }, cancellationToken);

        ActivePick = null;
    }

    /// <summary>
    ///     Preserves the open path when Revit reports a selection that this window sends.
    /// </summary>
    /// <param name="objects">The objects of the selection. Revit reports the elements of another open document as the selection of that document.</param>
    public void SkipNextSelection(IReadOnlyList<InspectedObject> objects)
    {
        _sentObjects = [..objects.Where(sentObject => sentObject.Element?.DocumentId is not { } documentId || documentId == _document.Id || _session.State.Documents.All(document => document.Id != documentId))];
    }

    /// <summary>
    ///     Opens the selection of the document that the window received.
    /// </summary>
    /// <remarks>A hidden window opens the selection when it becomes visible.</remarks>
    public void UpdateDocument()
    {
        _sentObjects = [];

        if (!_section.HasDocuments || _document.Id is null)
        {
            return;
        }

        if (!_loader.IsWindowVisible)
        {
            _isSelectionPending = HasSelection;
        }
        else if (_isSelectionPending)
        {
            OpenSelection();
        }
    }

    /// <summary>
    ///     Opens the selection that changed while the window was hidden.
    /// </summary>
    public void Resume()
    {
        if (_isSelectionPending && !_navigator.IsOpening)
        {
            OpenSelection();
        }

        _isSelectionPending = false;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _session.SelectionChanged -= OnSessionSelectionChanged;
    }

    private void OpenSelection()
    {
        _isSelectionPending = !_loader.IsWindowVisible || _document.Id is null;

        if (IsFollowing && _loader.IsWindowVisible && _document.Id is { } documentId && _session.GetSelection(documentId) is { Count: > 0 } objectIds)
        {
            OpenSelectionTask = OpenSelectionAsync(objectIds);
        }
    }

    /// <summary>
    ///     Opens the selection of the document.
    /// </summary>
    /// <remarks>Revit also reports the selection that this window sent. The section ignores it, because the person continues in the open list.</remarks>
    private async Task OpenSelectionAsync(IReadOnlyList<string> objectIds)
    {
        if (!await IsSentSelectionAsync(objectIds) && _document.Id is { } documentId && ReferenceEquals(_session.GetSelection(documentId), objectIds))
        {
            await _navigator.OpenSelectionAsync(objectIds);
        }
    }

    /// <summary>
    ///     Determines whether Revit reports the selection that this window sent.
    /// </summary>
    private async Task<bool> IsSentSelectionAsync(IReadOnlyList<string> objectIds)
    {
        var sentObjects = _sentObjects;
        _sentObjects = [];
        var isSent = false;

        if (objectIds.Count <= sentObjects.Count)
        {
            await _runner.RunAsync(async token => isSent = (await _objectPath.ReadObjectsAsync(objectIds, token)).HasSameObjects(sentObjects), CancellationToken.None);
        }

        return isSent;
    }

    private void OnSessionSelectionChanged(object? sender, DocumentSelectionChangedEventArgs eventArgs)
    {
        if (eventArgs.DocumentId == _document.Id)
        {
            OpenSelection();
        }
    }

    partial void OnIsFollowingChanged(bool value)
    {
        _sentObjects = [];
        OpenSelection();
    }
}

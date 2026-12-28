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

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Represents the tree of a section, its search, and the selection of Revit.
/// </summary>
internal sealed partial class ExplorerViewModel : ObservableObject, IDisposable
{
    /// <summary>
    ///     The time between the last typed character and the search.
    /// </summary>
    public static readonly TimeSpan SearchDelay = TimeSpan.FromMilliseconds(300);

    private readonly ILogger<ExplorerViewModel> _logger;
    private readonly OpenObjects _openObjects;
    private readonly ExplorerReader _reader;
    private readonly RevitRequests _requests;
    private readonly Section _section;
    private readonly ISelection _selection;
    private readonly RevitSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private readonly TimeProvider _timeProvider;

    private IReadOnlyList<string> _documentIds;
    private bool _isLoadPending = true;
    private bool _isSelectionPending;

    /// <summary>
    ///     The text of the search whose rows are in the tree.
    /// </summary>
    private string _loadedText = string.Empty;

    /// <summary>
    ///     The cancellation of the pages, or <see langword="null" /> while the first level loads.
    /// </summary>
    private CancellationTokenSource? _pageCancellation;

    /// <summary>
    ///     The last change of the objects that the section shows.
    /// </summary>
    private Task _objectChange = Task.CompletedTask;

    /// <summary>
    ///     The identifiers in <see cref="ObjectIds" /> that this view model releases.
    /// </summary>
    private IReadOnlyList<string> _retainedIds = [];

    /// <summary>
    ///     The cancellation of the last request for the selected objects.
    /// </summary>
    private CancellationTokenSource _objectCancellation = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="ExplorerViewModel" /> class.
    /// </summary>
    /// <param name="section">The section with the tree.</param>
    /// <param name="tree">The contract that reads the rows.</param>
    /// <param name="inspection">The contract that describes the objects.</param>
    /// <param name="selection">The contract that changes the selection in Revit.</param>
    /// <param name="session">The session with the documents and the selection of Revit.</param>
    /// <param name="requests">The requests of this view model.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="timeProvider">The clock of the search delay.</param>
    /// <param name="logger">The logger of the failed requests.</param>
    public ExplorerViewModel([ServiceKey] Section section, ITree tree, IInspection inspection, ISelection selection, RevitSession session, RevitRequests requests, OpenObjects openObjects, TimeProvider timeProvider, ILogger<ExplorerViewModel> logger)
    {
        _section = section;
        _selection = selection;
        _session = session;
        _requests = requests;
        _openObjects = openObjects;
        _timeProvider = timeProvider;
        _logger = logger;
        _reader = new ExplorerReader(section, tree, inspection, requests, openObjects);
        _documentIds = GetDocumentIds();

        Tree = new ExplorerTree(openObjects);
        Tree.SelectionChanged += OnTreeSelectionChanged;
        requests.IsWaitingChanged += OnRequestsIsWaitingChanged;
        session.StateChanged += OnSessionStateChanged;

        if (HasRevitSelection)
        {
            session.SelectionChanged += OnSessionSelectionChanged;
        }
    }

    /// <summary>
    ///     An event that is raised when the control scrolls to a row.
    /// </summary>
    /// <remarks>The argument is the place of the row among the rows of the expanded branches.</remarks>
    public event EventHandler<int>? RowRevealed;

    /// <summary>
    ///     Gets the rows of the tree.
    /// </summary>
    public ExplorerTree Tree { get; }

    /// <summary>
    ///     Gets the identifiers of the objects that the section shows.
    /// </summary>
    /// <remarks>The list is empty if only groups are selected. A change of the grouping or of the search preserves the objects.</remarks>
    [ObservableProperty]
    public partial IReadOnlyList<string> ObjectIds { get; private set; } = [];

    /// <summary>
    ///     Gets the descriptions of the objects that the section shows.
    /// </summary>
    /// <remarks>The descriptions change after <see cref="ObjectIds" />, when Revit returns them. The list excludes the deleted objects.</remarks>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedElements))]
    public partial IReadOnlyList<InspectedObject> SelectedObjects { get; private set; } = [];

    /// <summary>
    ///     Gets or sets the property that groups the elements.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GroupingIndex))]
    public partial TreeGrouping Grouping { get; set; }

    /// <summary>
    ///     Gets or sets the text of the search. An empty text shows the whole tree.
    /// </summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>
    ///     Gets or sets a value indicating whether the search covers the header.
    /// </summary>
    [ObservableProperty]
    public partial bool IsSearchOpen { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the section shows each new selection of Revit.
    /// </summary>
    [ObservableProperty]
    public partial bool IsFollowing { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether a person sees the window.
    /// </summary>
    /// <remarks>Only a visible window sends requests. A hidden window reads the last state of Revit when it becomes visible.</remarks>
    [ObservableProperty]
    public partial bool IsWindowVisible { get; set; }

    /// <summary>
    ///     Gets the kind of the object that a person picks in Revit, or <see langword="null" /> if no pick is active.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWaiting))]
    public partial PickKind? ActivePick { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the search found nothing.
    /// </summary>
    [ObservableProperty]
    public partial bool HasNoMatches { get; private set; }

    /// <summary>
    ///     Gets the message about the last failed request, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>
    ///     Gets or sets the index of the grouping in the order category, level, class.
    /// </summary>
    /// <remarks>A control without a selected item sends -1, and the grouping is unchanged.</remarks>
    public int GroupingIndex
    {
        get => (int)Grouping;
        set => Grouping = value < 0 ? Grouping : (TreeGrouping)value;
    }

    /// <summary>
    ///     Gets the text of the empty search, which names what the search finds.
    /// </summary>
    public string SearchPrompt => _section is Section.Model ? "Name, ID, UniqueId, or path" : "Name or path";

    /// <summary>
    ///     Gets a value indicating whether the tree has elements that a person can group.
    /// </summary>
    public bool HasGrouping => _section is Section.Model;

    /// <summary>
    ///     Gets a value indicating whether the section follows the selection of Revit and starts a pick.
    /// </summary>
    public bool HasRevitSelection => _section is Section.Model && _session.HasCapability(RevitCapability.UserInterface);

    /// <summary>
    ///     Gets a value indicating whether the section has an open document.
    /// </summary>
    /// <value>Always <see langword="true" /> in the section Revit, whose tree requires no document.</value>
    public bool HasDocument => _section is not Section.Model || _documentIds.Count > 0;

    /// <summary>
    ///     Gets a value indicating whether an element is selected.
    /// </summary>
    public bool HasSelectedElements => SelectedObjects.Any(selectedObject => selectedObject.Element is not null);

    /// <summary>
    ///     Gets a value indicating whether a request waits for Revit.
    /// </summary>
    /// <remarks>During a pick of this window, only an open dialog makes a request wait.</remarks>
    public bool IsWaiting => _requests.IsWaiting && (ActivePick is null || _session.State.WaitReason is WaitReason.DialogOpen);

    /// <summary>
    ///     Gets a value indicating whether <see cref="SelectedObjects" /> describes <see cref="ObjectIds" />.
    /// </summary>
    private bool HasDescriptions => ObjectIds.SequenceEqual(GetObjectIds(SelectedObjects));

    /// <summary>
    ///     Loads the page of a row that the control draws.
    /// </summary>
    /// <param name="row">The row.</param>
    public void ShowRow(ExplorerRow row)
    {
        Tree.Show(row);
        LoadVisiblePages();
    }

    /// <summary>
    ///     Removes a row that the control doesn't draw from the queue of the pages.
    /// </summary>
    /// <param name="row">The row.</param>
    public void HideRow(ExplorerRow row)
    {
        Tree.Hide(row);
    }

    /// <summary>
    ///     Copies the grouping, the search, and the expanded branches of another window. The new window doesn't follow the selection of Revit.
    /// </summary>
    /// <param name="source">The same section of the other window.</param>
    public void CopyFrom(ExplorerViewModel source)
    {
        IsFollowing = false;
        Grouping = source.Grouping;
        SearchText = source.SearchText;
        IsSearchOpen = source.IsSearchOpen;
        Tree.CopyExpansions(source.Tree);
    }

    /// <summary>
    ///     Creates the text for the clipboard.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains one line for each selected row: the ID of an element, or the name of another row.
    /// </returns>
    public async Task<string> CreateCopyTextAsync()
    {
        await WaitForSelectedObjectsAsync();

        var rows = Tree.SelectedRows;
        var lines = rows.Count > 0 ? rows.Select(row => GetCopyText(row.Object, row.Name)) : SelectedObjects.Select(selectedObject => GetCopyText(selectedObject, selectedObject.Name));

        return string.Join(Environment.NewLine, lines);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _session.StateChanged -= OnSessionStateChanged;
        _session.SelectionChanged -= OnSessionSelectionChanged;
        _requests.IsWaitingChanged -= OnRequestsIsWaitingChanged;

        LoadCommand.Cancel();
        PickCommand.Cancel();
        _pageCancellation?.Cancel();
        _objectCancellation.Cancel();
        _openObjects.Release(_retainedIds);
        Tree.Dispose();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        await RunAsync(async token =>
        {
            await Task.Delay(delay, _timeProvider, token);

            // The first level replaces the rows that the pages belong to
            _pageCancellation?.Cancel();
            _pageCancellation = null;

            if (HasDocument)
            {
                await LoadFirstLevelAsync(SearchText.Trim(), token);
            }
        }, cancellationToken);

        if (!cancellationToken.IsCancellationRequested)
        {
            _pageCancellation ??= new CancellationTokenSource();
            LoadVisiblePages();
            await RunAsync(token => SelectLoadedRowsAsync(shouldReveal: false, token), cancellationToken);
        }
    }

    private async Task LoadFirstLevelAsync(string searchText, CancellationToken cancellationToken)
    {
        var rows = searchText.Length > 0 ? await _reader.FindAsync(searchText, skip: 0, cancellationToken) : await _reader.ReadRootsAsync(Grouping, cancellationToken);

        _loadedText = searchText;
        Tree.Apply(Tree.Root, rows);
        HasNoMatches = searchText.Length > 0 && rows.Rows.Count == 0;
        ErrorMessage = null;
    }

    private void LoadVisiblePages()
    {
        if (!LoadVisiblePagesCommand.IsRunning)
        {
            LoadVisiblePagesCommand.Execute(null);
        }
    }

    [RelayCommand]
    private async Task LoadVisiblePagesAsync()
    {
        // The rows of one layout pass become visible one by one, and the last one determines the first page
        await Task.Yield();

        while (_pageCancellation is { IsCancellationRequested: false } cancellation && Tree.FindPendingRow() is { } row)
        {
            if (!await RunAsync(token => LoadPageAsync(row, token), cancellation.Token))
            {
                _pageCancellation = null;
            }
            else if (Tree.FindPendingRow() is null)
            {
                await RunAsync(token => SelectLoadedRowsAsync(shouldReveal: false, token), cancellation.Token);
            }
        }
    }

    private async Task LoadPageAsync(ExplorerRow row, CancellationToken cancellationToken)
    {
        var parent = row.Parent!;
        var skip = row.Index / ExplorerReader.PageSize * ExplorerReader.PageSize;

        var page = parent == Tree.Root ? await _reader.FindAsync(_loadedText, skip, cancellationToken) : await _reader.ReadChildrenAsync(parent.Content!.RowId, skip, cancellationToken);

        Tree.Apply(parent, page);
    }

    /// <summary>
    ///     Opens objects that Revit returned for this window, and selects their loaded rows.
    /// </summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenAsync(IReadOnlyList<string> objectIds)
    {
        _openObjects.Add(objectIds);
        ObjectIds = objectIds;
        _openObjects.Release(objectIds);

        return ChangeObjectsAsync(async token =>
        {
            SelectedObjects = await ReadObjectsAsync(objectIds, token);
            await SelectOnlyLoadedRowsAsync(token);
        });
    }

    /// <summary>
    ///     Selects the loaded rows of objects that a person opened in the list of members.
    /// </summary>
    /// <remarks>If the tree has no such row, the selected row still marks the start of the path.</remarks>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ShowAsync(IReadOnlyList<string> objectIds)
    {
        var isOther = !objectIds.SequenceEqual(ObjectIds);
        ObjectIds = objectIds;

        return ChangeObjectsAsync(async token =>
        {
            if (!HasDescriptions)
            {
                SelectedObjects = await ReadObjectsAsync(objectIds, token);
            }

            await SelectLoadedRowsAsync(shouldReveal: isOther, token);
        });
    }

    /// <summary>
    ///     Opens the selection of Revit.
    /// </summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task FollowAsync(IReadOnlyList<string> objectIds)
    {
        return ChangeObjectsAsync(async token =>
        {
            var objects = await ReadObjectsAsync(objectIds, token);
            var isSameSelection = HasDescriptions && objects.Select(selectedObject => selectedObject.Identity).ToHashSet().SetEquals(SelectedObjects.Select(selectedObject => selectedObject.Identity));

            // Revit also reports the selection that this window requested
            if (!isSameSelection)
            {
                ObjectIds = GetObjectIds(objects);
                SelectedObjects = objects;
            }

            await SelectOnlyLoadedRowsAsync(token);
        });
    }

    /// <summary>
    ///     Opens the objects of the rows that a person selected.
    /// </summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenSelectedRowsAsync()
    {
        return ChangeObjectsAsync(async token =>
        {
            var rows = Tree.SelectedRows;

            // A range can contain rows that were never visible
            foreach (var row in rows)
            {
                if (!row.IsLoaded && Tree.Contains(row))
                {
                    await LoadPageAsync(row, token);
                }
            }

            var objectRows = rows.Where(row => row.Content?.ObjectId is not null).ToArray();
            ObjectIds = [..objectRows.Select(row => row.Content!.ObjectId!)];

            var objects = await ReadObjectsAsync(ObjectIds, token);
            SetObjects(objectRows, objects);
            SelectedObjects = objects;
        });
    }

    /// <summary>
    ///     Loads the rows and the selected objects again.
    /// </summary>
    [RelayCommand]
    private void Refresh()
    {
        Tree.Invalidate();
        Load(TimeSpan.Zero);
        ReloadObjects();
    }

    private void ReloadObjects()
    {
        // The objects of a running command replace the selected ones
        if (IsWindowVisible && ObjectIds.Count > 0 && !OpenCommand.IsRunning && !ShowCommand.IsRunning)
        {
            ReloadObjectsCommand.Execute(null);
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ReloadObjectsAsync()
    {
        return ChangeObjectsAsync(async token => SelectedObjects = await ReadObjectsAsync(ObjectIds, token));
    }

    /// <summary>
    ///     Searches without a delay and opens the only match, for example the value at a path.
    /// </summary>
    [RelayCommand]
    private async Task OpenMatchAsync()
    {
        await LoadCommand.ExecuteAsync(TimeSpan.Zero);

        if (_loadedText.Length > 0 && _loadedText == SearchText.Trim() && Tree.Root.Children is [{ Content.ObjectId: not null } match])
        {
            Tree.Select([match]);
            OpenSelectedRowsCommand.Execute(null);
        }
    }

    [RelayCommand]
    private void OpenSearch()
    {
        IsSearchOpen = true;
    }

    [RelayCommand]
    private void CloseSearch()
    {
        IsSearchOpen = false;
    }

    [RelayCommand]
    private void CloseError()
    {
        ErrorMessage = null;
    }

    /// <summary>
    ///     Waits until a person picks an object in Revit and opens it. A canceled pick preserves the open objects.
    /// </summary>
    [RelayCommand(IncludeCancelCommand = true)]
    private async Task PickAsync(PickKind pickKind, CancellationToken cancellationToken)
    {
        ActivePick = pickKind;

        await RunAsync(async token =>
        {
            var result = await _requests.SendAsync(requestToken => _selection.PickAsync(new PickObjectRequest { PickKind = pickKind }, requestToken), token);

            if (result.ObjectId is { } objectId)
            {
                OpenCommand.Execute([objectId]);
            }
        }, cancellationToken);

        ActivePick = null;
    }

    [RelayCommand]
    private Task SelectInRevitAsync(CancellationToken cancellationToken)
    {
        return SendElementsAsync((objectIds, token) => _selection.SelectAsync(new SelectObjectsRequest { ObjectIds = objectIds }, token), cancellationToken);
    }

    [RelayCommand]
    private Task ShowInRevitAsync(CancellationToken cancellationToken)
    {
        return SendElementsAsync((objectIds, token) => _selection.ShowAsync(new ShowObjectsRequest { ObjectIds = objectIds }, token), cancellationToken);
    }

    /// <summary>
    ///     Sends the selected elements to Revit. If only groups are selected, the selection of Revit is unchanged.
    /// </summary>
    private Task SendElementsAsync(Func<IReadOnlyList<string>, CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        return RunAsync(async token =>
        {
            await WaitForSelectedObjectsAsync();

            if (GetElementIds() is { Count: > 0 } objectIds)
            {
                await _requests.SendAsync(requestToken => send(objectIds, requestToken), token);
            }
        }, cancellationToken);
    }

    /// <summary>
    ///     Replaces the pending request for the selected objects.
    /// </summary>
    private Task ChangeObjectsAsync(Func<CancellationToken, Task> change)
    {
        _objectCancellation.Cancel();
        _objectCancellation = new CancellationTokenSource();
        _objectChange = RunAsync(change, _objectCancellation.Token);

        return _objectChange;
    }

    /// <summary>
    ///     Waits until <see cref="SelectedObjects" /> describes the objects that the section shows.
    /// </summary>
    private async Task WaitForSelectedObjectsAsync()
    {
        while (!_objectChange.IsCompleted)
        {
            await _objectChange;
        }
    }

    private async Task<IReadOnlyList<InspectedObject>> ReadObjectsAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        var objects = await _reader.DescribeAsync(objectIds, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        return objects;
    }

    /// <summary>
    ///     Selects the loaded rows of the open objects.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result is <see langword="false" /> if the tree has no such row and the selected rows are unchanged; otherwise, <see langword="true" />.
    /// </returns>
    /// <remarks>
    ///     A row names only the identifier of its object, and each response contains another one.
    ///     The method requests the descriptions of the rows until it finds each object.
    /// </remarks>
    private async Task<bool> SelectLoadedRowsAsync(bool shouldReveal, CancellationToken cancellationToken)
    {
        var objects = SelectedObjects;
        var missingObjects = objects.Select(selectedObject => selectedObject.Identity).ToHashSet();
        var selectedRows = Tree.SelectedRows.Where(row => row.Object is { } selectedObject && missingObjects.Remove(selectedObject.Identity)).ToList();

        if (missingObjects.Count > 0)
        {
            var rows = Tree.LoadedRows.Where(row => row.Content!.ObjectId is not null).ToArray();
            await ReadRowObjectsAsync([..rows.Where(row => row.Object is null)], cancellationToken);

            // A person or Revit selected another object during the request
            if (objects != SelectedObjects)
            {
                return true;
            }

            selectedRows.AddRange(rows.Where(row => row.Object is { } rowObject && missingObjects.Remove(rowObject.Identity)));

            // The tree can load other rows during the request
            selectedRows.RemoveAll(row => !Tree.Contains(row));
        }

        if (selectedRows.Count == 0)
        {
            return false;
        }

        Tree.Select(selectedRows);

        if (shouldReveal)
        {
            RowRevealed?.Invoke(this, Tree.Reveal(selectedRows[0]));
        }

        return true;
    }

    /// <summary>
    ///     Selects the loaded rows of the open objects, or clears the selection if the tree has no such row.
    /// </summary>
    private async Task SelectOnlyLoadedRowsAsync(CancellationToken cancellationToken)
    {
        if (!await SelectLoadedRowsAsync(shouldReveal: true, cancellationToken))
        {
            Tree.Select([]);
        }
    }

    private async Task ReadRowObjectsAsync(ExplorerRow[] rows, CancellationToken cancellationToken)
    {
        if (rows.Length > 0)
        {
            SetObjects(rows, await ReadObjectsAsync([..rows.Select(row => row.Content!.ObjectId!)], cancellationToken));
        }
    }

    private static void SetObjects(IReadOnlyList<ExplorerRow> rows, IReadOnlyList<InspectedObject> objects)
    {
        var objectsById = objects.DistinctBy(rowObject => rowObject.ObjectId).ToDictionary(rowObject => rowObject.ObjectId);

        foreach (var row in rows)
        {
            row.Object = objectsById.GetValueOrDefault(row.Content!.ObjectId!);
        }
    }

    /// <summary>
    ///     Runs requests and shows the message of a failure.
    /// </summary>
    /// <returns><see langword="false" /> if a request failed; otherwise, <see langword="true" />.</returns>
    private async Task<bool> RunAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken)
    {
        try
        {
            await operation(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // A newer request replaces the canceled one
        }
        catch (Exception exception) when (exception is ConnectionLostException or ObjectDisposedException)
        {
            // The window closes together with the connection
            return false;
        }
        catch (RemoteRpcException exception)
        {
            LogRequestFailed(_logger, exception);
            ErrorMessage = GetErrorMessage(exception);

            return false;
        }

        return true;
    }

    private static string GetErrorMessage(RemoteRpcException exception)
    {
        return exception.DeserializedErrorData switch
        {
            RevitRejectedError error => string.Join(Environment.NewLine, error.Messages),
            ObjectDeletedError => "The element is deleted.",
            DocumentClosedError => "The document of the object is closed.",
            NotFoundError => "Revit selects and shows only the objects that a view contains.",
            _ => exception.Message
        };
    }

    private IReadOnlyList<string> GetElementIds()
    {
        return GetObjectIds(SelectedObjects.Where(selectedObject => selectedObject.Element is not null));
    }

    private static IReadOnlyList<string> GetObjectIds(IEnumerable<InspectedObject> objects)
    {
        return [..objects.Select(inspectedObject => inspectedObject.ObjectId)];
    }

    private IReadOnlyList<string> GetDocumentIds()
    {
        return [.._session.State.Documents.Select(document => document.Id)];
    }

    private static string? GetCopyText(InspectedObject? inspectedObject, string? name)
    {
        return inspectedObject?.Element is { } element ? element.ElementId.ToString(CultureInfo.InvariantCulture) : name;
    }

    private void OnTreeSelectionChanged(object? sender, EventArgs eventArgs)
    {
        OpenSelectedRowsCommand.Execute(null);
    }

    private void OnRequestsIsWaitingChanged(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(nameof(IsWaiting));
    }

    private void OnSessionStateChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => UpdateDocuments(), null);
    }

    private void OnSessionSelectionChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => FollowRevit(), null);
    }

    private void UpdateDocuments()
    {
        OnPropertyChanged(nameof(IsWaiting));
        var documentIds = GetDocumentIds();

        if (documentIds.SequenceEqual(_documentIds))
        {
            return;
        }

        _documentIds = documentIds;
        OnPropertyChanged(nameof(HasDocument));

        if (_section is Section.Model)
        {
            Tree.Clear();
            Load(TimeSpan.Zero);
            ReloadObjects();
        }
    }

    private void FollowRevit()
    {
        _isSelectionPending = !IsWindowVisible;

        if (IsFollowing && IsWindowVisible && _session.SelectedObjectIds is { Count: > 0 } objectIds)
        {
            FollowCommand.Execute(objectIds);
        }
    }

    partial void OnObjectIdsChanged(IReadOnlyList<string> value)
    {
        var retainedIds = _openObjects.Retain(value);
        _openObjects.Release(_retainedIds);
        _retainedIds = retainedIds;
    }

    partial void OnIsFollowingChanged(bool value)
    {
        FollowRevit();
    }

    partial void OnGroupingChanged(TreeGrouping value)
    {
        Load(TimeSpan.Zero);
    }

    partial void OnSearchTextChanged(string value)
    {
        Load(string.IsNullOrWhiteSpace(value) ? TimeSpan.Zero : SearchDelay);
    }

    partial void OnIsSearchOpenChanged(bool value)
    {
        if (!value)
        {
            SearchText = string.Empty;
        }
    }

    partial void OnIsWindowVisibleChanged(bool value)
    {
        if (!value)
        {
            PickCommand.Cancel();
            return;
        }

        if (_isLoadPending)
        {
            Load(TimeSpan.Zero);
            ReloadObjects();
        }

        // A command of Revit opened the window for its own objects
        if (_isSelectionPending && !OpenCommand.IsRunning)
        {
            FollowRevit();
        }

        _isSelectionPending = false;
    }

    private void Load(TimeSpan delay)
    {
        _isLoadPending = !IsWindowVisible;

        if (IsWindowVisible)
        {
            LoadCommand.Execute(delay);
        }
    }

    [LoggerMessage(LogLevel.Warning, "A request of the tree failed")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);
}

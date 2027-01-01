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

using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer.OpenRows;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Trees;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Represents the tree of a section, its search, and the selection of Revit.
/// </summary>
internal sealed partial class ExplorerViewModel : ObservableObject, ITreeSearch, IDisposable
{
    /// <summary>
    ///     The time between the last typed character and the search.
    /// </summary>
    public static readonly TimeSpan SearchDelay = TimeSpan.FromMilliseconds(300);

    private readonly ObjectCommands _commands;
    private readonly WindowDocument _document;
    private readonly ObjectReader _objectReader;
    private readonly ExplorerReader _reader;
    private readonly TreeRefreshSchedule _refreshSchedule;
    private readonly RevitRequests _requests;
    private readonly ExplorerSection _section;
    private readonly ISelection _selection;
    private readonly RevitSession _session;

    /// <summary>
    ///     The search for the open objects after a deletion from this window. The task result contains the place of their row if Revit deleted all of them.
    /// </summary>
    private Task<DeletedPlace?>? _deletionCheck;

    private IReadOnlyList<string> _documentIds;

    /// <summary>
    ///     A value indicating whether the section reads the selection when the window becomes visible or receives a document.
    /// </summary>
    private bool _isSelectionPending;

    /// <summary>
    ///     The objects of the last selection that this window sent to Revit.
    /// </summary>
    private IReadOnlyList<InspectedObject> _sentObjects = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ExplorerViewModel" /> class.
    /// </summary>
    /// <param name="section">The section with the tree.</param>
    /// <param name="selection">The contract that picks an object in Revit.</param>
    /// <param name="document">The document of the window.</param>
    /// <param name="session">The session with the documents and the selection of Revit.</param>
    /// <param name="requests">The requests of the tree.</param>
    /// <param name="reader">The reader of the rows.</param>
    /// <param name="tree">The rows of the tree.</param>
    /// <param name="objectPath">The open objects.</param>
    /// <param name="rowSelection">The rows that mark the open objects.</param>
    /// <param name="loader">The loading of the rows.</param>
    /// <param name="navigator">The navigator that replaces the open objects.</param>
    /// <param name="objectReader">The reader of the objects.</param>
    /// <param name="commands">The commands on the selected objects.</param>
    /// <param name="timeProvider">The clock of the updates.</param>
    public ExplorerViewModel([FromKeyedServices] ExplorerSection section, ISelection selection, WindowDocument document, RevitSession session, [FromKeyedServices] RevitRequests requests, [FromKeyedServices] ExplorerReader reader, [FromKeyedServices] ExplorerTree tree, [FromKeyedServices] OpenObjectPath objectPath, [FromKeyedServices] OpenRowSelection rowSelection, [FromKeyedServices] LevelLoader loader, [FromKeyedServices] ObjectNavigator navigator, [FromKeyedServices] ObjectReader objectReader, [FromKeyedServices] ObjectCommands commands, TimeProvider timeProvider)
    {
        _section = section;
        _selection = selection;
        _document = document;
        _session = session;
        _requests = requests;
        _reader = reader;
        _objectReader = objectReader;
        _commands = commands;
        _refreshSchedule = new TreeRefreshSchedule(timeProvider, UpdateAsync);
        _documentIds = GetDocumentIds();

        Tree = tree;
        ObjectPath = objectPath;
        RowSelection = rowSelection;
        Loader = loader;
        Navigator = navigator;
        tree.ExpandedDocumentId = document.Id;
        navigator.ObjectsChanging += OnNavigatorObjectsChanging;
        navigator.PathShown += OnNavigatorPathShown;
        document.PropertyChanged += OnDocumentPropertyChanged;
        requests.IsWaitingChanged += OnRequestsIsWaitingChanged;
        session.StateChanged += OnSessionStateChanged;

        if (section.HasDocuments)
        {
            session.ModelChanged += OnSessionModelChanged;
        }

        if (HasRevitSelection)
        {
            session.SelectionChanged += OnSessionSelectionChanged;
        }
    }

    /// <summary>
    ///     Gets the rows of the tree.
    /// </summary>
    public ExplorerTree Tree { get; }

    /// <summary>
    ///     Gets the objects that the section shows.
    /// </summary>
    public OpenObjectPath ObjectPath { get; }

    /// <summary>
    ///     Gets the rows that mark the open objects.
    /// </summary>
    public OpenRowSelection RowSelection { get; }

    /// <summary>
    ///     Gets the loading of the rows with the result of the search.
    /// </summary>
    public LevelLoader Loader { get; }

    /// <summary>
    ///     Gets the navigator that replaces the open objects.
    /// </summary>
    public ObjectNavigator Navigator { get; }

    /// <summary>
    ///     Gets the runner with the message about the last failed request.
    /// </summary>
    public RequestRunner Runner => _commands.Runner;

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
    ///     Gets or sets a value indicating whether the section shows each new selection in the document of the window.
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
    public string SearchPrompt => _section.SearchPrompt;

    IRelayCommand ITreeSearch.OpenMatchCommand => OpenMatchCommand;

    /// <summary>
    ///     Gets a value indicating whether the tree has elements that a person can group.
    /// </summary>
    public bool HasGrouping => _section.HasDocuments;

    /// <summary>
    ///     Gets a value indicating whether the section follows the selection of Revit and starts a pick.
    /// </summary>
    public bool HasRevitSelection => _section.HasDocuments && _session.HasCapability(RevitCapability.UserInterface);

    /// <summary>
    ///     Gets a value indicating whether the section has an open document.
    /// </summary>
    /// <value>Always <see langword="true" /> in the section Application, whose tree requires no document.</value>
    public bool HasDocument => _section.CanLoad(_documentIds);

    /// <summary>
    ///     Gets a value indicating whether a request waits for Revit.
    /// </summary>
    /// <remarks>During a pick of this window, only an open dialog makes a request wait.</remarks>
    public bool IsWaiting => _requests.IsWaiting && (ActivePick is null || _session.State.WaitReason is WaitReason.DialogOpen);

    /// <summary>
    ///     Gets the objects of the selected rows. If no row is selected, gets the objects that the section shows.
    /// </summary>
    /// <remarks>The list excludes the rows whose objects aren't described.</remarks>
    private IReadOnlyList<InspectedObject> RowObjects => Tree.SelectedRows is { Count: > 0 } rows ? [..rows.Select(row => row.Object).OfType<InspectedObject>()] : ObjectPath.SelectedObjects;

    /// <summary>
    ///     Loads the page of a row that the control draws.
    /// </summary>
    /// <param name="row">The row.</param>
    public void ShowRow(ExplorerRow row)
    {
        Tree.Show(row);
        Loader.LoadVisiblePages();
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
    ///     Preserves the open path when Revit reports a selection that this window sends.
    /// </summary>
    /// <param name="objects">The objects of the selection. Revit reports the elements of another open document as the selection of that document.</param>
    public void SkipNextSelection(IReadOnlyList<InspectedObject> objects)
    {
        _sentObjects = [..objects.Where(sentObject => sentObject.Element?.DocumentId is not { } documentId || documentId == _document.Id || !_documentIds.Contains(documentId))];
    }

    /// <summary>
    ///     Selects the next row if a deletion from this window removes all open objects.
    /// </summary>
    /// <param name="deletion">The running deletion.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result is <see langword="true" /> if the next update of the tree replaces or refreshes the open objects; otherwise, <see langword="false" />.
    /// </returns>
    /// <remarks>If Revit rejects the deletion or no row marks the open objects, the selection is unchanged.</remarks>
    public async Task<bool> SelectNextRowAsync(Task deletion)
    {
        var check = CheckDeletionAsync(deletion);
        _deletionCheck = check;

        return await check is not null;
    }

    /// <summary>
    ///     Copies the grouping, the search, and the expanded branches of another window.
    /// </summary>
    /// <param name="source">The same section of the other window.</param>
    public void CopyFrom(ExplorerViewModel source)
    {
        Grouping = source.Grouping;
        SearchText = source.SearchText;
        IsSearchOpen = source.IsSearchOpen;
        ObjectPath.CopyBranch(source.ObjectPath);
        Tree.CopyExpansions(source.Tree);
    }

    /// <summary>
    ///     Selects the texts that a person can copy from the selected rows.
    /// </summary>
    /// <returns>The texts. A group has only a name.</returns>
    public CopyChoices GetCopyChoices()
    {
        var choices = ObjectClipboardFormatter.GetChoices(CreateCopiedObjects());
        var rowCount = Tree.SelectedRows.Count;

        return choices with
        {
            Formats = choices.ObjectCount == 0 && rowCount > 0 ? [CopyFormat.ObjectName] : choices.Formats,
            ObjectCount = Math.Max(choices.ObjectCount, rowCount),
            MainFormat = choices.Formats.Contains(CopyFormat.Id) ? CopyFormat.Id : CopyFormat.ObjectName
        };
    }

    /// <summary>
    ///     Reads the descriptions of the objects in the selected rows for a command.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the objects. The description of a single object contains its commands.
    /// </returns>
    /// <remarks>If no row is selected, the method returns the objects that the section shows.</remarks>
    public async Task<IReadOnlyList<InspectedObject>> DescribeSelectionAsync()
    {
        await Navigator.WaitAsync();
        var rows = GetRowsWithoutDescription();
        await Runner.RunAsync(async token => ExplorerTree.Describe(rows, await ObjectPath.ReadObjectsAsync([..rows.Select(row => row.Content!.ObjectId!)], token)), CancellationToken.None);

        return RowObjects;
    }

    /// <summary>
    ///     Creates the text of the selected rows for the clipboard.
    /// </summary>
    /// <param name="format">The format, or <see langword="null" /> for the one of the key Ctrl+C.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains one line for each row with this text or a JSON array, or <see langword="null" /> if a person canceled the operation or a request failed.
    /// </returns>
    /// <remarks>A row without an ID, for example a group, has its name in place of the ID.</remarks>
    public Task<string?> CreateCopyTextAsync(CopyFormat? format)
    {
        return _commands.CreateCopyTextAsync(format, async token =>
        {
            await DescribeSelectionAsync();

            return (format ?? GetCopyChoices().MainFormat) switch
            {
                CopyFormat.Id when Tree.SelectedRows is { Count: > 0 } rows => CopyText.Join(rows.Select(row => row.Object?.Element?.ElementId.ToString(CultureInfo.InvariantCulture) ?? row.Name)),
                CopyFormat.ObjectName when Tree.SelectedRows is { Count: > 0 } rows => CopyText.Join(rows.Select(row => row.Object?.CompleteName ?? row.Name)),
                var selectedFormat => await new ObjectClipboardFormatter(_objectReader).CreateAsync(selectedFormat, CreateCopiedObjects(), token)
            };
        });
    }

    /// <summary>
    ///     Attempts to cancel the copying.
    /// </summary>
    /// <returns><see langword="true" /> if a copying was active; otherwise, <see langword="false" />.</returns>
    public bool TryCancelCopying()
    {
        return _commands.TryCancelCopying();
    }

    /// <summary>
    ///     Finds the page of the class of the object in the selected row.
    /// </summary>
    /// <returns>The address, or <see langword="null" /> if the objects have different classes or the documentation has no page.</returns>
    /// <remarks>The method ignores the rows whose objects aren't described.</remarks>
    public Uri? FindDocumentation()
    {
        return RowObjects.Select(rowObject => rowObject.Type).Distinct().ToArray() is [var type] ? DocumentationPage.Find(type, _session.RevitVersion) : null;
    }

    /// <summary>
    ///     Reads the missing descriptions of the objects in the selected rows and finds the page of their class.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the address, or <see langword="null" /> if the objects have different classes or the documentation has no page.
    /// </returns>
    /// <remarks>If all objects are described, the method returns a completed task.</remarks>
    public async Task<Uri?> FindDocumentationAsync()
    {
        if (GetRowsWithoutDescription().Length > 0)
        {
            await DescribeSelectionAsync();
        }

        return FindDocumentation();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _document.PropertyChanged -= OnDocumentPropertyChanged;
        _session.StateChanged -= OnSessionStateChanged;
        _session.ModelChanged -= OnSessionModelChanged;
        _session.SelectionChanged -= OnSessionSelectionChanged;
        _requests.IsWaitingChanged -= OnRequestsIsWaitingChanged;

        _refreshSchedule.Dispose();
        PickCommand.Cancel();
        OpenPathCommand.Cancel();
        _commands.TryCancelCopying();
    }

    /// <summary>
    ///     Opens the selection of the document.
    /// </summary>
    /// <remarks>Revit also reports the selection that this window sent. The section ignores it, because the person continues in the open list.</remarks>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task FollowAsync(IReadOnlyList<string> objectIds)
    {
        if (!await IsSentSelectionAsync(objectIds) && _document.Id is { } documentId && ReferenceEquals(_session.GetSelection(documentId), objectIds))
        {
            await Navigator.OpenSelectionAsync(objectIds);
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
            await Runner.RunAsync(async token => isSent = (await ObjectPath.ReadObjectsAsync(objectIds, token)).HasSameObjects(sentObjects), CancellationToken.None);
        }

        return isSent;
    }

    /// <summary>
    ///     Loads the rows and the selected objects again.
    /// </summary>
    [RelayCommand]
    private void Refresh()
    {
        Tree.Invalidate();
        Load(TimeSpan.Zero);
        Navigator.Refresh();
    }

    /// <summary>
    ///     Reads the rows and compares the open objects with the model after its change.
    /// </summary>
    private async Task UpdateAsync()
    {
        if (!IsWindowVisible)
        {
            Loader.Postpone();
            return;
        }

        var objectToken = ObjectPath.RequestToken;
        var deletedPlace = await FindDeletedPlaceAsync();

        if (deletedPlace is null)
        {
            await CheckObjectsAsync();
        }

        await Loader.WaitAsync();
        Tree.Invalidate();
        RowSelection.NextPlace = objectToken.IsCancellationRequested ? null : deletedPlace;
        await Loader.ReloadAsync();
        await Loader.WaitAsync();
        await Runner.RunAsync(Loader.LoadNextRowAsync, ObjectPath.RequestToken);

        if (RowSelection.NextPlace is not null)
        {
            RowSelection.NextPlace = null;
            Navigator.Refresh();
        }
    }

    /// <summary>
    ///     Waits for the running deletion from this window.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the place of the deleted row once for each deletion, or <see langword="null" />.
    /// </returns>
    private async Task<DeletedPlace?> FindDeletedPlaceAsync()
    {
        DeletedPlace? place = null;

        while (_deletionCheck is { } check)
        {
            place = await check;
            _deletionCheck = _deletionCheck == check ? null : _deletionCheck;
        }

        return place;
    }

    /// <summary>
    ///     Determines whether a deletion removed all open objects.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the place of the first selected row before the deletion, or <see langword="null" /> if the tree doesn't select the next row.
    /// </returns>
    private async Task<DeletedPlace?> CheckDeletionAsync(Task deletion)
    {
        var place = new DeletedPlace(Tree.GetSelectedPath(), Tree.Content.Grouping, Tree.Content.SearchText);
        var objectToken = ObjectPath.RequestToken;
        var hasObjects = true;

        await Task.WhenAny(deletion);

        if (deletion.IsCompletedSuccessfully && place.Path.Count > 0 && _section.HasDocuments && IsWindowVisible)
        {
            await Runner.RunAsync(async token => hasObjects = await HasOpenObjectsAsync(token), objectToken);
        }

        return hasObjects ? null : place;
    }

    private async Task<bool> HasOpenObjectsAsync(CancellationToken cancellationToken)
    {
        if (ObjectPath.Branch is { } branch)
        {
            foreach (var rowId in branch.RowIds)
            {
                if (await _reader.HasChildrenAsync(rowId, cancellationToken))
                {
                    return true;
                }
            }

            return false;
        }

        return (await _reader.FindBranchesAsync(ObjectPath.ObjectIds, Grouping, cancellationToken)).Any(static branch => branch.Rows.Count > 0) || (await ObjectPath.ReadObjectsAsync([..ObjectPath.ObjectIds.Take(1)], cancellationToken)).Count > 0;
    }

    /// <summary>
    ///     Finds the open objects that Revit deleted or returned.
    /// </summary>
    private async Task CheckObjectsAsync()
    {
        await Navigator.WaitAsync();

        if (!ObjectPath.IsObserved)
        {
            return;
        }

        await Runner.RunAsync(async token =>
        {
            if (await HasOtherObjectsAsync(token))
            {
                ObjectPath.SelectedObjects = await ObjectPath.ReadObjectsAsync(ObjectPath.ObjectIds, token);
                RowSelection.RepeatSearch();
            }
        }, ObjectPath.RequestToken);
    }

    private async Task<bool> HasOtherObjectsAsync(CancellationToken cancellationToken)
    {
        var knownIds = GetObjectIds(ObjectPath.SelectedObjects);
        string[] deletedIds = [..ObjectPath.ObjectIds.Except(knownIds)];

        if (knownIds.Count > 0 && (await ObjectPath.ReadObjectsAsync(knownIds, cancellationToken)).Count < knownIds.Count)
        {
            return true;
        }

        return deletedIds.Length > 0 && (await _reader.FindBranchesAsync(deletedIds, Grouping, cancellationToken)).Any(static branch => branch.Rows.Count > 0);
    }

    /// <summary>
    ///     Searches without a delay and opens the value at a path or the only match.
    /// </summary>
    [RelayCommand]
    private async Task OpenMatchAsync()
    {
        await Loader.LoadAsync(CreateContent());

        if (Tree.Content.SearchText != SearchText.Trim())
        {
            return;
        }

        if (Loader.Path is { } path)
        {
            await OpenPathCommand.ExecuteAsync(path);
        }
        else if (Tree.Content.IsSearch && Tree.Root.Children is [{ Content.ObjectId: not null } match])
        {
            Tree.Select([match]);
            _ = Navigator.OpenSelectedRowsAsync();
        }
    }

    /// <summary>
    ///     Opens the value at a path and closes the search.
    /// </summary>
    [RelayCommand]
    private Task OpenPathAsync(ValuePath path, CancellationToken cancellationToken)
    {
        return Navigator.OpenPathAsync(path, cancellationToken);
    }

    [RelayCommand]
    private void CloseSearch()
    {
        IsSearchOpen = false;
    }

    /// <summary>
    ///     Waits until a person picks an object in Revit and opens it. A canceled pick preserves the open objects.
    /// </summary>
    [RelayCommand(IncludeCancelCommand = true)]
    private async Task PickAsync(PickKind pickKind, CancellationToken cancellationToken)
    {
        ActivePick = pickKind;

        await Runner.RunAsync(async token =>
        {
            var result = await _requests.SendAsync(requestToken => _selection.PickAsync(new PickObjectRequest { PickKind = pickKind }, requestToken), token);

            if (result.ObjectId is { } objectId)
            {
                _ = Navigator.OpenAsync([objectId]);
            }
        }, cancellationToken);

        ActivePick = null;
    }

    /// <summary>
    ///     Runs a command of the selected object and opens the objects that it returned.
    /// </summary>
    [RelayCommand]
    private Task RunActionAsync(TargetedAction targetedAction, CancellationToken cancellationToken)
    {
        return _commands.RunActionAsync(targetedAction, objectIds => _ = Navigator.OpenAsync(objectIds), cancellationToken);
    }

    /// <summary>
    ///     Deletes the elements of the selected rows after a confirmation.
    /// </summary>
    [RelayCommand]
    private Task DeleteAsync(CancellationToken cancellationToken)
    {
        return _commands.DeleteAsync(DescribeSelectionAsync, async deletion =>
        {
            var hasNextRow = await SelectNextRowAsync(deletion);
            await deletion;

            if (!hasNextRow && !ObjectPath.IsObserved)
            {
                Navigator.Refresh();
            }
        }, cancellationToken);
    }

    [RelayCommand]
    private Task SelectInRevitAsync(CancellationToken cancellationToken)
    {
        return _commands.SelectAsync(DescribeSelectionAsync, SkipNextSelection, cancellationToken);
    }

    [RelayCommand]
    private Task ShowInRevitAsync(CancellationToken cancellationToken)
    {
        return _commands.ShowAsync(DescribeSelectionAsync, SkipNextSelection, cancellationToken);
    }

    private ExplorerRow[] GetRowsWithoutDescription()
    {
        return Tree.SelectedRows.Where(static row => row is { Content.ObjectId: not null, Object: null }).ToArray();
    }

    private IReadOnlyList<CopiedObject> CreateCopiedObjects()
    {
        return [..RowObjects.Select(rowObject => CopiedObject.Create(rowObject, _session))];
    }

    private static IReadOnlyList<string> GetObjectIds(IEnumerable<InspectedObject> objects)
    {
        return [..objects.Select(inspectedObject => inspectedObject.ObjectId)];
    }

    private IReadOnlyList<string> GetDocumentIds()
    {
        return [.._session.State.Documents.Select(document => document.Id)];
    }

    private void OnNavigatorObjectsChanging(object? sender, EventArgs eventArgs)
    {
        _deletionCheck = null;
    }

    private void OnNavigatorPathShown(object? sender, EventArgs eventArgs)
    {
        IsSearchOpen = false;
    }

    private void OnRequestsIsWaitingChanged(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(nameof(IsWaiting));
    }

    private void OnSessionStateChanged(object? sender, EventArgs eventArgs)
    {
        UpdateDocuments();
    }

    private void OnSessionSelectionChanged(object? sender, DocumentSelectionChangedEventArgs eventArgs)
    {
        if (eventArgs.DocumentId == _document.Id)
        {
            FollowRevit();
        }
    }

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        _sentObjects = [];
        Tree.ExpandedDocumentId = _document.Id;

        if (!_section.HasDocuments || _document.Id is null)
        {
            return;
        }

        Load(TimeSpan.Zero);

        if (!IsWindowVisible)
        {
            _isSelectionPending = HasRevitSelection;
        }
        else if (_isSelectionPending)
        {
            FollowRevit();
        }
    }

    private void OnSessionModelChanged(object? sender, EventArgs eventArgs)
    {
        _refreshSchedule.Report();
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

        if (_section.HasDocuments)
        {
            if (!HasDocument)
            {
                Tree.Clear();
                Tree.DiscardSuspendedRows();
            }

            Load(TimeSpan.Zero);
            Navigator.ReloadObjects();
        }
    }

    private void FollowRevit()
    {
        _isSelectionPending = !IsWindowVisible || _document.Id is null;

        if (IsFollowing && IsWindowVisible && _document.Id is { } documentId && _session.GetSelection(documentId) is { Count: > 0 } objectIds)
        {
            FollowCommand.Execute(objectIds);
        }
    }

    partial void OnIsFollowingChanged(bool value)
    {
        _sentObjects = [];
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
        Loader.IsWindowVisible = value;

        if (!value)
        {
            PickCommand.Cancel();
            return;
        }

        if (Loader.IsPostponed)
        {
            Load(TimeSpan.Zero);
            Navigator.ReloadObjects();
        }

        if (_isSelectionPending && !Navigator.IsOpening)
        {
            FollowRevit();
        }

        _isSelectionPending = false;
    }

    private void Load(TimeSpan delay)
    {
        Loader.Load(CreateContent(), delay);
    }

    private TreeContent CreateContent()
    {
        return new TreeContent { SearchText = SearchText.Trim(), Grouping = Grouping, DocumentIds = _documentIds };
    }
}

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

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tools;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Deletion;
using RevitLookup.Desktop.Documentation;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.CommandLine;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows;
using StreamJsonRpc;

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

    private readonly CopyOperation _copying = new();
    private readonly ElementDeletion _deletion;
    private readonly WindowDocument _document;
    private readonly ILogger<ExplorerViewModel> _logger;
    private readonly ObjectReader _objectReader;
    private readonly OpenObjects _openObjects;
    private readonly PathReader _pathReader;
    private readonly ExplorerReader _reader;
    private readonly RevitRequests _requests;
    private readonly RowFinder _rowFinder;
    private readonly Section _section;
    private readonly ISelection _selection;
    private readonly RevitSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private readonly TerminalProgram _terminalProgram;
    private readonly TimeProvider _timeProvider;
    private readonly TreeUpdates _updates;

    /// <summary>
    ///     The search for the open objects after a deletion from this window. The task result contains the place of their row if Revit deleted all of them.
    /// </summary>
    private Task<DeletedPlace?>? _deletionCheck;

    private IReadOnlyList<string> _documentIds;

    /// <summary>
    ///     The rows that the tree selects when the list shows their objects, or <see langword="null" />.
    /// </summary>
    private FoundRows? _foundRows;

    /// <summary>
    ///     A value indicating whether another page of the tree can contain a row of the open objects.
    /// </summary>
    private bool _hasMissingRows;

    private bool _isLoadPending = true;

    /// <summary>
    ///     A value indicating whether the section reads the selection when the window becomes visible or receives a document.
    /// </summary>
    private bool _isSelectionPending;

    /// <summary>
    ///     The objects of the last selection that this window sent to Revit.
    /// </summary>
    private IReadOnlyList<InspectedObject> _sentObjects = [];

    /// <summary>
    ///     A value indicating whether the next loaded level removes <see cref="ErrorMessage" />. An update after a change of the model preserves the message about a command.
    /// </summary>
    private bool _canRemoveError;

    /// <summary>
    ///     The documents whose rows are in the tree.
    /// </summary>
    private IReadOnlyList<string> _loadedDocumentIds = [];

    /// <summary>
    ///     The grouping whose rows are in the tree.
    /// </summary>
    private TreeGrouping _loadedGrouping;

    /// <summary>
    ///     The text of the search whose rows are in the tree.
    /// </summary>
    private string _loadedText = string.Empty;

    /// <summary>
    ///     The objects of the selected rows.
    /// </summary>
    private IReadOnlyList<string> _markedIds = [];

    /// <summary>
    ///     The number of the selected rows that mark an open object.
    /// </summary>
    private int _markedRowCount;

    /// <summary>
    ///     The place whose row the tree selects when it has the content after a deletion, or <see langword="null" />.
    /// </summary>
    private DeletedPlace? _nextPlace;

    /// <summary>
    ///     The objects on each step of the open path. The last step contains <see cref="ObjectIds" />.
    /// </summary>
    private IReadOnlyList<IReadOnlyList<string>> _openPath = [];

    /// <summary>
    ///     The value of <see cref="_openPath" /> before the search.
    /// </summary>
    private IReadOnlyList<IReadOnlyList<string>> _suspendedPath = [];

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
    ///     The number of the active searches for the rows of the open objects.
    /// </summary>
    private int _rowSearchCount;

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
    /// <param name="editing">The contract that changes the model.</param>
    /// <param name="tools">The contract that runs the commands of the objects.</param>
    /// <param name="selection">The contract that changes the selection in Revit.</param>
    /// <param name="document">The document of the window.</param>
    /// <param name="session">The session with the documents and the selection of Revit.</param>
    /// <param name="requests">The requests of this view model.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="descriptions">The descriptions of the objects.</param>
    /// <param name="generalSettings">The settings with the units of the values.</param>
    /// <param name="terminalProgram">The program of the copied commands.</param>
    /// <param name="deletionDialog">The dialog before the deletion of elements.</param>
    /// <param name="timeProvider">The clock of the search delay and the updates.</param>
    /// <param name="logger">The logger of the failed requests.</param>
    public ExplorerViewModel([ServiceKey] Section section, ITree tree, IInspection inspection, IEditing editing, ITools tools, ISelection selection, WindowDocument document, RevitSession session, RevitRequests requests, OpenObjects openObjects, ObjectDescriptions descriptions, SettingsFile<GeneralSettings> generalSettings, TerminalProgram terminalProgram, IDeletionDialog deletionDialog, TimeProvider timeProvider, ILogger<ExplorerViewModel> logger)
    {
        _section = section;
        _selection = selection;
        _document = document;
        _session = session;
        _requests = requests;
        _openObjects = openObjects;
        _terminalProgram = terminalProgram;
        _timeProvider = timeProvider;
        _logger = logger;
        _reader = new ExplorerReader(section, document, tree, descriptions, requests, openObjects);
        _objectReader = new ObjectReader(inspection, editing, tools, selection, requests, openObjects, descriptions, generalSettings);
        _deletion = new ElementDeletion(deletionDialog, _objectReader);
        _pathReader = new PathReader(_objectReader, openObjects, session, document);
        _updates = new TreeUpdates(timeProvider, UpdateAsync);
        _documentIds = GetDocumentIds();

        Tree = new ExplorerTree(openObjects) { ExpandedDocumentId = document.Id };
        _rowFinder = new RowFinder(Tree, _reader, session);
        Tree.SelectionChanged += OnTreeSelectionChanged;
        document.PropertyChanged += OnDocumentPropertyChanged;
        requests.IsWaitingChanged += OnRequestsIsWaitingChanged;
        session.StateChanged += OnSessionStateChanged;

        if (section is Section.Model)
        {
            session.ModelChanged += OnSessionModelChanged;
        }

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
    ///     An event that is raised when the tree shows the result of another search, or its own rows after a search.
    /// </summary>
    /// <remarks>The argument is <see langword="true" /> for a result.</remarks>
    public event EventHandler<bool>? SearchShown;

    /// <summary>
    ///     An event that is raised when the tree has only the row of the element or the document that contains the open object.
    /// </summary>
    /// <remarks>The argument is the object of the row. The handlers retain it, because the row can disappear.</remarks>
    public event EventHandler<InspectedObject>? OwnerFound;

    /// <summary>
    ///     An event that is raised when a person opens the path in the search.
    /// </summary>
    /// <remarks>The handlers retain the objects of the path, because the view model releases them after the event.</remarks>
    public event EventHandler<OpenedPath>? PathOpened;

    /// <summary>
    ///     An event that is raised when the view model knows the section with the objects of a command, or when another section contains the first object of a path.
    /// </summary>
    /// <remarks>The handlers retain the objects, because the view model releases them after the event.</remarks>
    public event EventHandler<SectionContent>? SectionFound;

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
    public partial IReadOnlyList<InspectedObject> SelectedObjects { get; private set; } = [];

    /// <summary>
    ///     Gets a value indicating whether the view model requests the objects that replace <see cref="ObjectIds" />, or compares them with the open ones.
    /// </summary>
    /// <remarks>The section reads the open objects after these requests.</remarks>
    [ObservableProperty]
    public partial bool IsFindingObjects { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the view model requests the rows of the open objects.
    /// </summary>
    /// <remarks>The section shows the objects together with their rows.</remarks>
    [ObservableProperty]
    public partial bool IsFindingRows { get; private set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the section shows the previous objects in place of <see cref="ObjectIds" />.
    /// </summary>
    /// <remarks>The tree marks the previous objects until the value is <see langword="false" />.</remarks>
    [ObservableProperty]
    public partial bool IsReplacingObjects { get; set; }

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
    ///     Gets a value indicating whether the search found nothing.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRows))]
    public partial bool HasNoMatches { get; private set; }

    /// <summary>
    ///     Gets the path in the search, or <see langword="null" /> if the text isn't a path or the tree has several rows for it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRows))]
    public partial ValuePath? Path { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the tree has rows for the text of the search.
    /// </summary>
    public bool HasRows => !HasNoMatches && Path is null;

    /// <summary>
    ///     Gets the message about the last failed request, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether <see cref="ErrorMessage" /> is about a reading of the rows, which a person can repeat.
    /// </summary>
    [ObservableProperty]
    public partial bool CanReload { get; private set; }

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

    IRelayCommand ITreeSearch.OpenMatchCommand => OpenMatchCommand;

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
    /// <value>Always <see langword="true" /> in the section Application, whose tree requires no document.</value>
    public bool HasDocument => _section is not Section.Model || _documentIds.Count > 0;

    /// <summary>
    ///     Gets a value indicating whether a request waits for Revit.
    /// </summary>
    /// <remarks>During a pick of this window, only an open dialog makes a request wait.</remarks>
    public bool IsWaiting => _requests.IsWaiting && (ActivePick is null || _session.State.WaitReason is WaitReason.DialogOpen);

    /// <summary>
    ///     Gets the branch whose objects are open, or <see langword="null" /> if the open objects have separate rows.
    /// </summary>
    public ExplorerBranch? Branch => _rowFinder.Branch is { } branch && branch.ObjectIds == ObjectIds ? branch : null;

    /// <summary>
    ///     Gets a value indicating whether the view model finds a deletion and a return of the open objects itself.
    /// </summary>
    /// <remarks>One request describes the objects. A larger set and a branch show the changes after a refresh.</remarks>
    public bool IsObservingObjects => Branch is null && ObjectIds.Count <= ExplorerReader.PageSize;

    /// <summary>
    ///     Gets a value indicating whether the view model opens objects that Revit returned.
    /// </summary>
    private bool IsOpeningObjects => OpenCommand.IsRunning || OpenRequestedCommand.IsRunning;

    /// <summary>
    ///     Gets a value indicating whether <see cref="SelectedObjects" /> describes <see cref="ObjectIds" />.
    /// </summary>
    private bool HasDescriptions => ObjectIds.SequenceEqual(GetObjectIds(SelectedObjects));

    /// <summary>
    ///     Gets the objects of the selected rows. If no row is selected, gets the objects that the section shows.
    /// </summary>
    /// <remarks>The list excludes the rows whose objects aren't described.</remarks>
    private IReadOnlyList<InspectedObject> RowObjects => Tree.SelectedRows is { Count: > 0 } rows ? [..rows.Select(row => row.Object).OfType<InspectedObject>()] : SelectedObjects;

    /// <summary>
    ///     Gets the grouping of the rows in the tree, or <see langword="null" /> for the result of a search.
    /// </summary>
    private TreeGrouping? RowGrouping => _loadedText.Length > 0 ? null : _loadedGrouping;

    /// <summary>
    ///     Gets a value indicating whether the tree has the grouping and the search of the place whose row it selects after a deletion.
    /// </summary>
    private bool HasNextPlace => _nextPlace is { } place && place.Grouping == _loadedGrouping && place.SearchText == _loadedText;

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
    ///     Opens the object of a selected row that marks a value of this object.
    /// </summary>
    /// <param name="row">The row that a person clicked.</param>
    /// <remarks>A click on another row changes the selection, and the section opens the object without this method.</remarks>
    public void OpenOwner(ExplorerRow row)
    {
        if (Tree.SelectedRows.Contains(row) && row is { Content.ObjectId: { } objectId, Object: { } owner } && !ObjectIds.Contains(objectId) && SelectedObjects.All(selectedObject => !selectedObject.Identity.Equals(owner.Identity)))
        {
            OpenSelectedRowsCommand.Execute(null);
        }
    }

    /// <summary>
    ///     Preserves the open path when Revit reports a selection that this window sends.
    /// </summary>
    /// <param name="objects">The objects of the selection. Revit reports the elements of another open document as the selection of that document.</param>
    public void IgnoreSelection(IReadOnlyList<InspectedObject> objects)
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
        _rowFinder.Branch = source._rowFinder.Branch;
        Tree.CopyExpansions(source.Tree);
    }

    /// <summary>
    ///     Selects the texts that a person can copy from the selected rows.
    /// </summary>
    /// <returns>The texts. A group has only a name.</returns>
    public CopyOptions GetCopyOptions()
    {
        var options = ObjectCopier.GetOptions(CreateCopiedObjects());
        var rowCount = Tree.SelectedRows.Count;

        return options with
        {
            Formats = options.ObjectCount == 0 && rowCount > 0 ? [CopyFormat.ObjectName] : options.Formats,
            ObjectCount = Math.Max(options.ObjectCount, rowCount),
            MainFormat = options.Formats.Contains(CopyFormat.Id) ? CopyFormat.Id : CopyFormat.ObjectName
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
        await WaitForSelectedObjectsAsync();
        var rows = GetRowsWithoutDescription();
        await RunAsync(async token => SetObjects(rows, await ReadObjectsAsync([..rows.Select(row => row.Content!.ObjectId!)], token)), CancellationToken.None);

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
    public async Task<string?> CreateCopyTextAsync(CopyFormat? format)
    {
        string? text = null;
        await RunAsync(async _ => text = await _copying.RunAsync(async token =>
        {
            await DescribeSelectionAsync();

            return (format ?? GetCopyOptions().MainFormat) switch
            {
                CopyFormat.Id when Tree.SelectedRows is { Count: > 0 } rows => CopyText.Join(rows.Select(row => row.Object?.Element?.ElementId.ToString(CultureInfo.InvariantCulture) ?? row.Name)),
                CopyFormat.ObjectName when Tree.SelectedRows is { Count: > 0 } rows => CopyText.Join(rows.Select(row => row.Object?.CompleteName ?? row.Name)),
                var selectedFormat => await new ObjectCopier(_objectReader).CreateAsync(selectedFormat, CreateCopiedObjects(), token)
            };
        }), CancellationToken.None);

        return format is CopyFormat.Command && text is { Length: > 0 } ? _terminalProgram.CompleteCommand(text) : text;
    }

    /// <summary>
    ///     Attempts to cancel the copying.
    /// </summary>
    /// <returns><see langword="true" /> if a copying was active; otherwise, <see langword="false" />.</returns>
    public bool TryCancelCopying()
    {
        return _copying.TryCancel();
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

        _updates.Dispose();
        LoadCommand.Cancel();
        PickCommand.Cancel();
        OpenPathCommand.Cancel();
        _copying.TryCancel();
        _pageCancellation?.Cancel();
        _objectCancellation.Cancel();
        DiscardFoundRows();
        _openObjects.Release(_retainedIds);
        Tree.Dispose();
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        await RunAsync(token => Task.Delay(delay, _timeProvider, token), cancellationToken);

        if (!cancellationToken.IsCancellationRequested)
        {
            await FindRowsAsync(() => LoadRowsAsync(cancellationToken));
        }
    }

    private async Task LoadRowsAsync(CancellationToken cancellationToken)
    {
        // The first level replaces the rows that the pages belong to
        _pageCancellation?.Cancel();
        _pageCancellation = null;
        var isReplaced = false;

        if (HasDocument && !await RunAsync(async token => isReplaced = await LoadFirstLevelAsync(SearchText.Trim(), Grouping, token), cancellationToken))
        {
            CanReload = true;
        }

        if (!cancellationToken.IsCancellationRequested)
        {
            _pageCancellation ??= new CancellationTokenSource();
            LoadVisiblePages();
            await RunAsync(token => SelectAppearedRowsAsync(shouldReveal: isReplaced, token), cancellationToken);
        }
    }

    /// <summary>
    ///     Replaces the first level together with the visible rows below it.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result is <see langword="true" /> if the control scrolls to the open objects in the new rows; otherwise, <see langword="false" />.
    /// </returns>
    /// <remarks>The previous rows are visible at most during <see cref="InspectorViewModel.ReplacementDelay" />. After this time, the tree shows each page as soon as Revit returns it.</remarks>
    private async Task<bool> LoadFirstLevelAsync(string searchText, TreeGrouping grouping, CancellationToken cancellationToken)
    {
        var documentIds = _documentIds;
        var isSearch = searchText.Length > 0;
        var hasOtherDocuments = !documentIds.SequenceEqual(_loadedDocumentIds);
        var hasOtherRoots = searchText != _loadedText || grouping != _loadedGrouping || !Tree.HasFirstLevel;
        var isReplaced = isSearch || hasOtherRoots;
        var documentExpansions = isSearch || _loadedText.Length > 0 ? ReadOnlyDictionary<string, bool>.Empty : Tree.DocumentExpansions;
        FoundRows? foundRows = null;

        using var pages = new PendingPages(_reader, _openObjects);
        var reading = ReadFirstLevelAsync(searchText, grouping, documentExpansions, pages, cancellationToken);

        if (Tree.HasFirstLevel)
        {
            using var delay = new CancellationTokenSource(InspectorViewModel.ReplacementDelay, _timeProvider);
            using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, delay.Token);

            try
            {
                await reading.WaitAsync(waiting.Token);

                if (!hasOtherRoots)
                {
                    await ReadVisiblePagesAsync(pages, waiting.Token);
                }

                foundRows = await ReadVisibleBranchesAsync(isReplaced && !isSearch ? grouping : null, pages, waiting.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                if (!isSearch && (isReplaced || _loadedDocumentIds.Except(documentIds).Any()))
                {
                    Tree.Clear();
                }
            }
        }

        var path = await reading;
        var isOtherSearch = searchText != _loadedText;
        var hasPreviousObjects = false;

        if (grouping != _loadedGrouping)
        {
            Tree.DiscardSuspendedRows();
        }
        else if (!isSearch)
        {
            hasPreviousObjects = Tree.Resume() && _openPath == _suspendedPath;
        }
        else if (_loadedText.Length == 0)
        {
            Tree.Suspend();
            _suspendedPath = _openPath;
        }

        _loadedText = searchText;
        _loadedGrouping = grouping;
        _loadedDocumentIds = documentIds;
        Path = path;
        HasNoMatches = isSearch && pages.Roots is [] && path is null;

        if (_canRemoveError)
        {
            _canRemoveError = false;
            ErrorMessage = null;
        }

        Tree.Apply(pages.Take(), hasOtherRoots);

        if (isOtherSearch)
        {
            SearchShown?.Invoke(this, isSearch);
        }

        if (foundRows is not null)
        {
            ShowFoundRows(foundRows with { ShouldReveal = !hasPreviousObjects });
        }
        else
        {
            _rowFinder.Forget();
            // After the undo of a deletion, the tree contains the row of the open element again
            _hasMissingRows |= isReplaced || hasOtherDocuments || _markedRowCount == 0;
        }

        SelectNextRow();

        return isReplaced && !isSearch && !hasPreviousObjects;
    }

    /// <summary>
    ///     Reads the first level of the tree or of the result of a search.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the path in the text of the search, or <see langword="null" />.
    /// </returns>
    private async Task<ValuePath?> ReadFirstLevelAsync(string searchText, TreeGrouping grouping, IReadOnlyDictionary<string, bool> documentExpansions, PendingPages pages, CancellationToken cancellationToken)
    {
        var rows = searchText.Length > 0 ? await _reader.FindAsync(searchText, skip: 0, cancellationToken) : await _reader.ReadRootsAsync(grouping, cancellationToken);
        pages.Add(new LevelPage(ParentId: null, rows));

        if (searchText.Length == 0)
        {
            Tree.SetExpansions(rows.Rows, documentExpansions);

            return null;
        }

        // The rows of the documents contain the matches
        Tree.Expand(rows.Rows.Where(row => row is { ObjectId: not null, ChildCount: > 0 }));

        return rows.TotalCount <= 1 ? await FindPathAsync(searchText, rows, cancellationToken) : null;
    }

    /// <summary>
    ///     Reads the rows that are visible together with the new first level.
    /// </summary>
    /// <param name="grouping">The new grouping of the tree, or <see langword="null" /> if the selected rows remain.</param>
    /// <param name="pages">The instance with the first level that receives the other pages.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the rows of the open objects in the new tree, or <see langword="null" />.
    /// </returns>
    private async Task<FoundRows?> ReadVisibleBranchesAsync(TreeGrouping? grouping, PendingPages pages, CancellationToken cancellationToken)
    {
        var path = _openPath;
        var reading = Task.WhenAll(Tree.SelectUnloadedBranches(pages.Roots!).Select(root => pages.ReadAsync(root.RowId, index: 0, cancellationToken)));
        FoundRows? foundRows = null;

        if (grouping is not null && path.Count > 0)
        {
            _rowFinder.Forget();
            foundRows = await _rowFinder.FindAsync(path, () => ReadSelectedObjectsAsync(cancellationToken), grouping, pages, cancellationToken);
        }

        await reading;

        return path == _openPath ? foundRows : null;
    }

    /// <summary>
    ///     Reads the visible rows below the same first level again.
    /// </summary>
    /// <param name="pages">The instance that receives the pages.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous read operation.</returns>
    /// <remarks>The rows of all levels change at once.</remarks>
    private Task ReadVisiblePagesAsync(PendingPages pages, CancellationToken cancellationToken)
    {
        return Task.WhenAll(Tree.FindOutdatedPages().Select(page => pages.ReadAsync(page.ParentId, page.Index, cancellationToken)));
    }

    /// <summary>
    ///     Finds the path in the text of the search.
    /// </summary>
    /// <remarks>A row with the same name or ID has priority over a path without members and keys.</remarks>
    private async Task<ValuePath?> FindPathAsync(string searchText, TreeRows rows, CancellationToken cancellationToken)
    {
        var isPath = ValuePath.TryParse(searchText, out var path) && (!path.IsName || rows.Rows.Count == 0);

        return isPath && await _pathReader.HasStartAsync(path!, cancellationToken) ? path : null;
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
                _canRemoveError = true;
                CanReload = true;
            }
            else if (Tree.FindPendingRow() is null)
            {
                await RunAsync(token => SelectAppearedRowsAsync(shouldReveal: false, token), cancellation.Token);
            }
        }
    }

    private async Task LoadPageAsync(ExplorerRow row, CancellationToken cancellationToken)
    {
        var parent = row.Parent!;
        var skip = ExplorerReader.GetPageStart(row.Index);

        var page = parent == Tree.Root ? await _reader.FindAsync(_loadedText, skip, cancellationToken) : await _reader.ReadChildrenAsync(parent.Content!.RowId, skip, cancellationToken);

        Tree.Apply(parent, page);
        _rowFinder.Describe(SelectedObjects);
        SelectNextRow();
    }

    /// <summary>
    ///     Opens objects that Revit returned for this window, and selects their rows.
    /// </summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenAsync(IReadOnlyList<string> objectIds)
    {
        _openObjects.Add(objectIds);

        var change = ChangeObjectsAsync(token => SelectRowsAsync(() => SetPath([objectIds]), shouldReveal: true, token));

        _openObjects.Release(objectIds);

        return change;
    }

    /// <summary>
    ///     Opens the objects that a command of Revit requested, or finds the other section that contains them.
    /// </summary>
    /// <remarks>
    ///     The section reads the objects before Revit describes the first of them.
    ///     If another section contains this object, the section returns to its open path.
    /// </remarks>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task OpenRequestedAsync(IReadOnlyList<string> objectIds)
    {
        _openObjects.Add(objectIds);

        await ChangeObjectsAsync(token => FindRowsAsync(async () =>
        {
            var previousPath = _openPath;
            var retainedIds = _openObjects.Retain(ObjectIds);
            var section = _section;

            try
            {
                IsFindingObjects = true;
                SetPath([objectIds]);

                if (await ReadObjectsAsync([objectIds[0]], token) is [var firstObject])
                {
                    section = await _reader.FindSectionAsync(firstObject, token);
                    token.ThrowIfCancellationRequested();

                    if (section != _section)
                    {
                        SetPath(previousPath);
                    }
                    else if (objectIds.Count == 1)
                    {
                        SelectedObjects = [firstObject];
                    }
                }
            }
            finally
            {
                if (!token.IsCancellationRequested)
                {
                    SectionFound?.Invoke(this, new SectionContent(section) { ObjectIds = objectIds });
                }

                _openObjects.Release(retainedIds);
            }

            IsFindingObjects = false;
            await SelectRowsAsync(static () => { }, shouldReveal: section == _section, token);
        }));

        _openObjects.Release(objectIds);
    }

    /// <summary>
    ///     Selects the rows of objects that a person opened in the list of members.
    /// </summary>
    /// <remarks>If the last object of the path has no row, the tree marks the nearest object before it that has one.</remarks>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ShowAsync(IReadOnlyList<IReadOnlyList<string>> path)
    {
        var isOther = !ObjectIds.SequenceEqual(path.LastOrDefault() ?? []);

        return ChangeObjectsAsync(token => SelectRowsAsync(() => SetPath(path), isOther, token));
    }

    /// <summary>
    ///     Opens the selection of the document.
    /// </summary>
    /// <remarks>
    ///     The section reads the objects before Revit describes them.
    ///     If the selection has the same number of objects and their descriptions show the same objects, the section returns to its open path.
    ///     Revit also reports the selection that this window sent. The section ignores it, because the person continues in the open list.
    /// </remarks>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task FollowAsync(IReadOnlyList<string> objectIds)
    {
        if (await IsSentSelectionAsync(objectIds) || _document.Id is not { } documentId || _session.GetSelection(documentId) != objectIds)
        {
            return;
        }

        if (!HasDescriptions || ObjectIds.Count != objectIds.Count)
        {
            await ChangeObjectsAsync(token => SelectRowsAsync(() => SetPath([objectIds]), shouldReveal: true, token));

            return;
        }

        await ChangeObjectsAsync(token => FindRowsAsync(async () =>
        {
            var previousPath = _openPath;
            var previousObjects = SelectedObjects;
            var retainedIds = _openObjects.Retain(ObjectIds);

            try
            {
                IsFindingObjects = true;
                var reading = ReadObjectsAsync(objectIds, token);
                SetPath([objectIds]);
                var objects = await reading;

                if (HasSameObjects(objects, previousObjects))
                {
                    SetPath(previousPath);
                }
                else
                {
                    SetPath([GetObjectIds(objects)]);
                    SelectedObjects = objects;
                }

                IsFindingObjects = false;
                await FindOpenRowsAsync(() => ReadSelectedObjectsAsync(token), shouldReveal: true, token);
            }
            finally
            {
                _openObjects.Release(retainedIds);
            }
        }));
    }

    private async Task OpenBranchAsync(IReadOnlyList<TreeRow> rows, bool isSelected, CancellationToken cancellationToken)
    {
        var branch = await _reader.ReadBranchAsync(rows, cancellationToken);
        _rowFinder.Branch = branch;

        if (isSelected)
        {
            OpenMarkedObjects(branch.ObjectIds, Tree.SelectedRows.Count);
        }
        else
        {
            SetPath(branch.ObjectIds.Count == 0 ? [] : [branch.ObjectIds]);
        }

        SelectedObjects = [];
        IsFindingObjects = false;
        _openObjects.Release(branch.ObjectIds);
    }

    /// <summary>
    ///     Opens the objects of the rows that are already selected.
    /// </summary>
    private void OpenMarkedObjects(IReadOnlyList<string> objectIds, int rowCount)
    {
        // The change of the path clears a selection that doesn't mark its objects
        _markedIds = objectIds;
        SetPath(objectIds.Count == 0 ? [] : [objectIds]);
        _markedRowCount = rowCount;
        _hasMissingRows = false;
    }

    private static bool HasSelectedParent(ExplorerRow row, IReadOnlyList<ExplorerRow> selectedRows)
    {
        for (var parent = row.Parent; parent is not null; parent = parent.Parent)
        {
            // A row with an object represents only this object
            if (parent.Content is { ObjectId: null } && selectedRows.Contains(parent))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     Determines whether Revit reports the selection that this window sent.
    /// </summary>
    private async Task<bool> IsSentSelectionAsync(IReadOnlyList<string> objectIds)
    {
        var sentObjects = _sentObjects;
        _sentObjects = [];
        var isSent = false;

        // Two rows can contain one object
        if (objectIds.Count <= sentObjects.Count)
        {
            await RunAsync(async token => isSent = HasSameObjects(await ReadObjectsAsync(objectIds, token), sentObjects), CancellationToken.None);
        }

        return isSent;
    }

    private static bool HasSameObjects(IEnumerable<InspectedObject> objects, IEnumerable<InspectedObject> otherObjects)
    {
        return objects.Select(inspectedObject => inspectedObject.Identity).ToHashSet().SetEquals(otherObjects.Select(inspectedObject => inspectedObject.Identity));
    }

    /// <summary>
    ///     Opens a branch and selects its row.
    /// </summary>
    /// <param name="group">The branch.</param>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task OpenGroupAsync(ObjectGroup group)
    {
        return ChangeObjectsAsync(async token =>
        {
            IsFindingObjects = true;
            await OpenBranchAsync([new TreeRow { RowId = group.RowId, Name = group.Name, ChildCount = group.ObjectCount }], isSelected: false, token);
            await FindRowsAsync(() => FindOpenRowsAsync(() => ReadSelectedObjectsAsync(token), shouldReveal: true, token));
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
                    IsFindingObjects = true;
                    await LoadPageAsync(row, token);
                }
            }

            if (rows.Any(row => row.Content is { ObjectId: null }))
            {
                IsFindingObjects = true;
                await OpenBranchAsync([..rows.Where(row => row.Content is not null && !HasSelectedParent(row, rows)).Select(row => row.Content!)], isSelected: true, token);
                return;
            }

            var objectRows = rows.Where(row => row.Content?.ObjectId is not null).ToArray();
            OpenMarkedObjects([..objectRows.Select(row => row.Content!.ObjectId!)], objectRows.Length);
            IsFindingObjects = false;

            foreach (var row in objectRows)
            {
                _rowFinder.Remember(row.Content!.ObjectId!, row.Content.RowId);
            }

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
        RefreshObjects();
    }

    /// <summary>
    ///     Reads the selected objects again.
    /// </summary>
    private void RefreshObjects()
    {
        // The branch can contain other objects than before
        if (Branch is { } branch && Tree.FindRows(branch.RowIds) is { Count: > 0 } rows)
        {
            ReloadBranchCommand.Execute([..rows.Select(row => row.Content!)]);
        }
        else
        {
            ReloadObjects();
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ReloadBranchAsync(IReadOnlyList<TreeRow> rows)
    {
        return ChangeObjectsAsync(token => OpenBranchAsync(rows, isSelected: true, token));
    }

    /// <summary>
    ///     Reads the open objects again without the rows of the tree.
    /// </summary>
    /// <remarks>The method does nothing while the tree opens other objects.</remarks>
    public void ReloadObjects()
    {
        // The objects of a running command replace the selected ones
        if (IsWindowVisible && ObjectIds.Count > 0 && Branch is null && !IsOpeningObjects && !ShowCommand.IsRunning)
        {
            ReloadObjectsCommand.Execute(null);
        }
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task ReloadObjectsAsync()
    {
        // The objects are the same, and a running request for their rows continues
        var reading = RunAsync(ReadDescriptionsAsync, _objectCancellation.Token);
        _objectChange = Task.WhenAll(_objectChange, reading);

        return reading;

        async Task ReadDescriptionsAsync(CancellationToken cancellationToken)
        {
            var objectIds = ObjectIds;
            var objects = await ReadObjectsAsync(objectIds, cancellationToken);

            if (ObjectIds == objectIds)
            {
                SelectedObjects = objects;
            }
        }
    }

    /// <summary>
    ///     Reads the rows and compares the open objects with the model after its change.
    /// </summary>
    private async Task UpdateAsync()
    {
        if (!IsWindowVisible)
        {
            _isLoadPending = true;
            return;
        }

        var objectCancellation = _objectCancellation;
        var deletedPlace = await FindDeletedPlaceAsync();

        if (deletedPlace is null)
        {
            await CheckObjectsAsync();
        }

        await WaitForRowsAsync();
        Tree.Invalidate();
        // A person can open other objects during the requests
        _nextPlace = _objectCancellation == objectCancellation ? deletedPlace : null;
        await LoadCommand.ExecuteAsync(TimeSpan.Zero);
        await WaitForRowsAsync();
        await RunAsync(LoadNextRowAsync, _objectCancellation.Token);

        // Another grouping or search has no row at the place of the deleted one
        if (_nextPlace is not null)
        {
            _nextPlace = null;
            RefreshObjects();
        }
    }

    /// <summary>
    ///     Waits for the rows of the last grouping or search.
    /// </summary>
    private async Task WaitForRowsAsync()
    {
        while (LoadCommand is { IsRunning: true, ExecutionTask: { } loading })
        {
            await loading;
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
        var place = new DeletedPlace(Tree.GetSelectedPath(), _loadedGrouping, _loadedText);
        var objectCancellation = _objectCancellation;
        var hasObjects = true;

        await Task.WhenAny(deletion);

        if (deletion.IsCompletedSuccessfully && place.Path.Count > 0 && _section is Section.Model && IsWindowVisible)
        {
            await RunAsync(async token => hasObjects = await HasOpenObjectsAsync(token), objectCancellation.Token);
        }

        return hasObjects ? null : place;
    }

    private async Task<bool> HasOpenObjectsAsync(CancellationToken cancellationToken)
    {
        if (Branch is { } branch)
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

        // One request finds all elements. An object without a place in the tree requires its description
        return (await _reader.FindBranchesAsync(ObjectIds, Grouping, cancellationToken)).Any(static branch => branch.Rows.Count > 0) || (await ReadObjectsAsync([..ObjectIds.Take(1)], cancellationToken)).Count > 0;
    }

    /// <summary>
    ///     Loads the rows that <see cref="SelectNextRow" /> requires and that can be outside the visible part of the tree.
    /// </summary>
    private async Task LoadNextRowAsync(CancellationToken cancellationToken)
    {
        // Only the loading of the first level replaces its rows, except in the pages of a search
        while (HasNextPlace && FindOutdatedRow() is { } row && (row.Parent != Tree.Root || _loadedText.Length > 0))
        {
            await LoadPageAsync(row, cancellationToken);
        }

        SelectNextRow();
    }

    /// <summary>
    ///     Selects the row at the place of the deleted one when the tree has the content after the deletion.
    /// </summary>
    private void SelectNextRow()
    {
        if (!HasNextPlace || FindOutdatedRow() is not null)
        {
            return;
        }

        // The tree marks the owner of an object without a row, and this owner can remain in the model
        if (Tree.SelectedRows.Count == 0 && Tree.FindRow(_nextPlace!.Path) is { } row)
        {
            Tree.Select([row]);
        }

        OpenSelectedRowsCommand.Execute(null);
    }

    /// <summary>
    ///     Finds a selected row or the next row whose content was read before the deletion.
    /// </summary>
    private ExplorerRow? FindOutdatedRow()
    {
        return Tree.SelectedRows.Append(Tree.FindRow(_nextPlace!.Path)).FirstOrDefault(static row => row is { IsLoaded: false } or { IsOutdated: true });
    }

    /// <summary>
    ///     Finds the open objects that Revit deleted or returned.
    /// </summary>
    private async Task CheckObjectsAsync()
    {
        await WaitForSelectedObjectsAsync();

        if (!IsObservingObjects)
        {
            return;
        }

        await RunAsync(async token =>
        {
            if (await HasOtherObjectsAsync(token))
            {
                SelectedObjects = await ReadObjectsAsync(ObjectIds, token);
                _hasMissingRows = true;
            }
        }, _objectCancellation.Token);
    }

    private async Task<bool> HasOtherObjectsAsync(CancellationToken cancellationToken)
    {
        var knownIds = GetObjectIds(SelectedObjects);
        string[] deletedIds = [..ObjectIds.Except(knownIds)];

        if (knownIds.Count > 0 && (await ReadObjectsAsync(knownIds, cancellationToken)).Count < knownIds.Count)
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
        await LoadCommand.ExecuteAsync(TimeSpan.Zero);

        if (_loadedText != SearchText.Trim())
        {
            return;
        }

        if (Path is { } path)
        {
            await OpenPathCommand.ExecuteAsync(path);
        }
        else if (_loadedText.Length > 0 && Tree.Root.Children is [{ Content.ObjectId: not null } match])
        {
            Tree.Select([match]);
            OpenSelectedRowsCommand.Execute(null);
        }
    }

    /// <summary>
    ///     Opens the value at a path and closes the search.
    /// </summary>
    [RelayCommand]
    private async Task OpenPathAsync(ValuePath path, CancellationToken cancellationToken)
    {
        IsFindingObjects = true;

        await RunAsync(async token =>
        {
            using var openedPath = await _pathReader.ReadAsync(path, token);

            if (openedPath is null)
            {
                CanReload = false;
                ErrorMessage = "Only a part of the path exists in this model.";
                return;
            }

            var section = await _reader.FindSectionAsync(openedPath.Start, token);
            token.ThrowIfCancellationRequested();

            if (section == _section)
            {
                PathOpened?.Invoke(this, openedPath);
            }
            else
            {
                SectionFound?.Invoke(this, new SectionContent(section) { Path = openedPath });
            }

            IsSearchOpen = false;
        }, cancellationToken);

        IsFindingObjects = false;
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

    /// <summary>
    ///     Runs a command of the selected object and opens the objects that it returned.
    /// </summary>
    [RelayCommand]
    private Task RunActionAsync(ObjectCommand command, CancellationToken cancellationToken)
    {
        return RunAsync(async token =>
        {
            var objectIds = await _objectReader.RunActionAsync(command.ObjectId, command.Action.Id, token);

            if (objectIds.Count > 0)
            {
                OpenCommand.Execute(objectIds);
            }
        }, cancellationToken);
    }

    /// <summary>
    ///     Deletes the elements of the selected rows after a confirmation.
    /// </summary>
    [RelayCommand]
    private Task DeleteAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = null;

        return RunAsync(async token =>
        {
            if (await _deletion.StartAsync(await DescribeSelectionAsync(), token) is not { } deletion)
            {
                return;
            }

            var hasNextRow = await SelectNextRowAsync(deletion);
            await deletion;

            if (!hasNextRow && !IsObservingObjects)
            {
                RefreshObjects();
            }
        }, cancellationToken);
    }

    [RelayCommand]
    private Task SelectInRevitAsync(CancellationToken cancellationToken)
    {
        return SendSelectionAsync(_objectReader.SelectAsync, cancellationToken);
    }

    [RelayCommand]
    private Task ShowInRevitAsync(CancellationToken cancellationToken)
    {
        return SendSelectionAsync(_objectReader.ShowAsync, cancellationToken);
    }

    /// <summary>
    ///     Sends the selected elements to Revit. If only groups are selected, the selection of Revit is unchanged.
    /// </summary>
    private Task SendSelectionAsync(Func<IReadOnlyList<string>, CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        return RunAsync(async token =>
        {
            if ((await DescribeSelectionAsync()).Where(static rowObject => rowObject.IsSelectable).ToArray() is { Length: > 0 } objects)
            {
                IgnoreSelection(objects);
                await send(GetObjectIds(objects), token);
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
        _deletionCheck = null;
        _nextPlace = null;
        DiscardFoundRows();
        _objectChange = ChangeObjectsAsync(change, _objectCancellation.Token);

        return _objectChange;
    }

    private async Task ChangeObjectsAsync(Func<CancellationToken, Task> change, CancellationToken cancellationToken)
    {
        await RunAsync(change, cancellationToken);

        if (!cancellationToken.IsCancellationRequested)
        {
            IsFindingObjects = false;
        }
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

    private async Task<IReadOnlyList<InspectedObject>> ReadSelectedObjectsAsync(CancellationToken cancellationToken)
    {
        // The table describes the objects of a branch, which can contain the whole model
        if (Branch is not null)
        {
            return [];
        }

        return HasDescriptions ? SelectedObjects : await ReadObjectsAsync(ObjectIds, cancellationToken);
    }

    private void SetPath(IReadOnlyList<IReadOnlyList<string>> path)
    {
        _openPath = path;
        _hasMissingRows = path.Count > 0;
        ObjectIds = path.LastOrDefault() ?? [];
    }

    /// <summary>
    ///     Runs a search for the rows of the open objects.
    /// </summary>
    private async Task FindRowsAsync(Func<Task> find)
    {
        _rowSearchCount++;
        IsFindingRows = true;

        try
        {
            await find.Invoke();
        }
        finally
        {
            _rowSearchCount--;
            IsFindingRows = _rowSearchCount > 0;
        }
    }

    /// <summary>
    ///     Opens objects, describes them, and selects their rows.
    /// </summary>
    /// <remarks>
    ///     If the tree isn't loaded, its loading selects the rows.
    ///     Several objects open together with their rows before Revit describes all of them.
    /// </remarks>
    private async Task SelectRowsAsync(Action open, bool shouldReveal, CancellationToken cancellationToken)
    {
        var description = Task.CompletedTask;

        await FindRowsAsync(() =>
        {
            open.Invoke();

            var reading = ReadSelectedObjectsAsync(cancellationToken);
            description = ShowDescriptionsAsync(reading);
            var search = FindOpenRowsAsync(() => reading, shouldReveal, cancellationToken);

            return ObjectIds.Count == 1 ? Task.WhenAll(description, search) : search;
        });

        await description;
    }

    private async Task ShowDescriptionsAsync(Task<IReadOnlyList<InspectedObject>> reading)
    {
        SelectedObjects = await reading;
    }

    private async Task FindOpenRowsAsync(Func<Task<IReadOnlyList<InspectedObject>>> describe, bool shouldReveal, CancellationToken cancellationToken)
    {
        if (!Tree.HasFirstLevel || _openPath.Count == 0)
        {
            return;
        }

        var pages = new PendingPages(_reader, _openObjects);

        try
        {
            var finding = _rowFinder.FindAsync(_openPath, describe, RowGrouping, pages, cancellationToken);

            if (!finding.IsCompleted && !IsReplacingObjects)
            {
                ClearClosedRows();
            }

            var foundRows = await finding;
            cancellationToken.ThrowIfCancellationRequested();
            ShowFoundRows(foundRows with { ShouldReveal = shouldReveal });
        }
        catch
        {
            pages.Dispose();
            throw;
        }
    }

    /// <summary>
    ///     Selects the rows of the open objects after a change of the tree.
    /// </summary>
    /// <remarks>
    ///     A change of the objects cancels the requests, because it finds the rows of the next objects itself.
    ///     After a deletion from this window, <see cref="SelectNextRow" /> replaces the open objects.
    /// </remarks>
    private async Task SelectAppearedRowsAsync(bool shouldReveal, CancellationToken cancellationToken)
    {
        if (HasNextPlace || (!_hasMissingRows && Tree.SelectedRows.Count >= _markedRowCount))
        {
            return;
        }

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _objectCancellation.Token);

        try
        {
            await FindOpenRowsAsync(() => ReadSelectedObjectsAsync(cancellation.Token), shouldReveal, cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
        }
    }

    /// <summary>
    ///     Selects the rows of the open objects when the section shows the objects.
    /// </summary>
    private void ShowFoundRows(FoundRows foundRows)
    {
        DiscardFoundRows();
        _foundRows = foundRows;

        if (foundRows.Owner is { } owner && _openPath.Count == 1)
        {
            OwnerFound?.Invoke(this, owner);
        }

        if (!IsReplacingObjects)
        {
            SelectFoundRows();
        }
    }

    private void SelectFoundRows()
    {
        if (_foundRows is not { } foundRows)
        {
            ClearClosedRows();
            return;
        }

        _foundRows = null;
        Tree.Apply(foundRows.Pages.Take(), hasOtherRoots: false);

        var rows = Tree.FindRows([..foundRows.Rows.Select(foundRow => foundRow.RowId)]);

        // The loading of the tree finds the rows again after it replaced the previous ones
        if (rows.Count < foundRows.Rows.Count || foundRows.Grouping != RowGrouping)
        {
            ClearClosedRows();
            return;
        }

        foreach (var (row, foundRow) in rows.Zip(foundRows.Rows))
        {
            row.Object = foundRow.Object ?? row.Object;
        }

        _rowFinder.Describe(SelectedObjects);
        Tree.Select(rows);
        _markedIds = foundRows.ObjectIds;
        _markedRowCount = rows.Count;
        _hasMissingRows = foundRows.HasMissingRows;

        if (foundRows.ShouldReveal && rows.Count > 0)
        {
            RowRevealed?.Invoke(this, Tree.Reveal(rows));
        }
    }

    /// <summary>
    ///     Clears the selection if its rows mark no object of the open path.
    /// </summary>
    private void ClearClosedRows()
    {
        if (_openPath.Count > 0 && !_openPath.Any(objectIds => objectIds.SequenceEqual(_markedIds)))
        {
            Tree.Select([]);
            _markedIds = [];
            _markedRowCount = 0;
        }
    }

    private void DiscardFoundRows()
    {
        _foundRows?.Pages.Dispose();
        _foundRows = null;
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
            CanReload = false;
            ErrorMessage = exception.UserMessage;

            return false;
        }

        return true;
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

    private void OnSessionSelectionChanged(object? sender, string documentId)
    {
        _synchronizationContext.Post(_ =>
        {
            if (documentId == _document.Id)
            {
                FollowRevit();
            }
        }, null);
    }

    private void OnDocumentPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        _sentObjects = [];
        Tree.ExpandedDocumentId = _document.Id;

        if (_section is not Section.Model || _document.Id is null)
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
        _synchronizationContext.Post(_ => _updates.Report(), null);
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
            if (!HasDocument)
            {
                Tree.Clear();
                Tree.DiscardSuspendedRows();
            }

            Load(TimeSpan.Zero);
            ReloadObjects();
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

    partial void OnObjectIdsChanged(IReadOnlyList<string> value)
    {
        var retainedIds = _openObjects.Retain(value);
        _openObjects.Release(_retainedIds);
        _retainedIds = retainedIds;
    }

    partial void OnSelectedObjectsChanged(IReadOnlyList<InspectedObject> value)
    {
        _rowFinder.Describe(value);
    }

    partial void OnIsReplacingObjectsChanged(bool value)
    {
        if (!value)
        {
            SelectFoundRows();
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
        if (_isSelectionPending && !IsOpeningObjects)
        {
            FollowRevit();
        }

        _isSelectionPending = false;
    }

    private void Load(TimeSpan delay)
    {
        _isLoadPending = !IsWindowVisible;
        _canRemoveError = true;

        if (IsWindowVisible)
        {
            LoadCommand.Execute(delay);
        }
    }

    [LoggerMessage(LogLevel.Warning, "A request of the tree failed")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);
}

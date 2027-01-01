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
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer.OpenRows;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Explorer.Rows;

/// <summary>
///     Loads the levels of the tree for a grouping or for a search.
/// </summary>
/// <param name="section">The section with the tree.</param>
/// <param name="tree">The rows of the tree.</param>
/// <param name="reader">The requests of the rows.</param>
/// <param name="objectPath">The open objects.</param>
/// <param name="rowSelection">The rows that mark the open objects.</param>
/// <param name="pathReader">The reader of the path in the text of a search.</param>
/// <param name="runner">The runner of the requests, which shows their errors.</param>
/// <param name="timeProvider">The clock of the delays.</param>
/// <remarks>Only a visible window sends requests. A hidden window loads the rows when it becomes visible.</remarks>
internal sealed partial class LevelLoader([FromKeyedServices] ExplorerSection section, [FromKeyedServices] ExplorerTree tree, [FromKeyedServices] ExplorerReader reader, [FromKeyedServices] OpenObjectPath objectPath, [FromKeyedServices] OpenRowSelection rowSelection, [FromKeyedServices] PathReader pathReader, [FromKeyedServices] RequestRunner runner, TimeProvider timeProvider) : ObservableObject, IDisposable
{
    private readonly RequestCancellation _loadCancellation = new();

    /// <summary>
    ///     A value indicating whether the next loaded level removes the message of the runner. An update after a change of the model preserves the message about a command.
    /// </summary>
    private bool _canRemoveError;

    /// <summary>
    ///     The cancellation of the pages, or <see langword="null" /> while the first level loads.
    /// </summary>
    private RequestCancellation? _pageCancellation;

    private Task _pageLoading = Task.CompletedTask;

    /// <summary>
    ///     The steps of the open path before the search.
    /// </summary>
    private IReadOnlyList<IReadOnlyList<string>> _suspendedPath = [];

    /// <summary>
    ///     An event that is raised when the tree shows the result of another search, or its own rows after a search.
    /// </summary>
    public event EventHandler<SearchShownEventArgs>? SearchShown;

    /// <summary>
    ///     Gets the search, the grouping, and the documents whose rows the last loading requests.
    /// </summary>
    public TreeContent Content { get; private set; } = new();

    /// <summary>
    ///     Gets the last loading of the first level.
    /// </summary>
    public Task Loading { get; private set; } = Task.CompletedTask;

    /// <summary>
    ///     Gets a value indicating whether the pages of the visible rows load.
    /// </summary>
    public bool IsLoadingPages => !_pageLoading.IsCompleted;

    /// <summary>
    ///     Gets a value indicating whether the tree loads when the window becomes visible.
    /// </summary>
    public bool IsLoadingDeferred { get; private set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether a person sees the window.
    /// </summary>
    public bool IsWindowVisible { get; set; }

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
    ///     Replaces the rows of the tree and removes the message about the previous loading.
    /// </summary>
    /// <param name="content">The search, the grouping, and the documents.</param>
    /// <param name="delay">The time before the first request.</param>
    public void Load(TreeContent content, TimeSpan delay)
    {
        Content = content;
        IsLoadingDeferred = !IsWindowVisible;
        _canRemoveError = true;

        if (IsWindowVisible)
        {
            _ = StartAsync(delay);
        }
    }

    /// <summary>
    ///     Replaces the rows of the tree without a delay.
    /// </summary>
    /// <param name="content">The search, the grouping, and the documents.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task LoadAsync(TreeContent content)
    {
        Content = content;

        return StartAsync(TimeSpan.Zero);
    }

    /// <summary>
    ///     Loads the same rows again.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task ReloadAsync()
    {
        return StartAsync(TimeSpan.Zero);
    }

    /// <summary>
    ///     Loads the rows when the window becomes visible.
    /// </summary>
    public void DeferLoading()
    {
        IsLoadingDeferred = true;
    }

    /// <summary>
    ///     Waits for the rows of the last grouping or search.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task WaitAsync()
    {
        while (!Loading.IsCompleted)
        {
            await Loading;
        }
    }

    /// <summary>
    ///     Loads the pages of the rows that the control draws.
    /// </summary>
    public void LoadVisiblePages()
    {
        if (_pageLoading.IsCompleted)
        {
            _pageLoading = LoadVisiblePagesAsync();
        }
    }

    /// <summary>
    ///     Loads the page that contains a row.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task LoadPageAsync(ExplorerRow row, CancellationToken cancellationToken)
    {
        var parent = row.Parent!;
        var skip = ExplorerReader.GetPageStart(row.Index);

        var page = parent == tree.Root ? await reader.FindAsync(tree.Content.SearchText, skip, cancellationToken) : await reader.ReadChildrenAsync(parent.Content!.RowId, skip, cancellationToken);

        tree.Apply(parent, page);
        rowSelection.Update();
    }

    /// <summary>
    ///     Loads the rows that <see cref="OpenRowSelection.SelectNextRow" /> requires and that can be outside the visible part of the tree, and selects the next row.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task LoadNextRowAsync(CancellationToken cancellationToken)
    {
        while (rowSelection.FindOutdatedRow() is { } row && (row.Parent != tree.Root || tree.Content.IsSearch))
        {
            await LoadPageAsync(row, cancellationToken);
        }

        rowSelection.SelectNextRow();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _loadCancellation.Dispose();
        _pageCancellation?.Dispose();
    }

    private Task StartAsync(TimeSpan delay)
    {
        _loadCancellation.Restart();
        Loading = LoadAsync(delay, _loadCancellation.Token);

        return Loading;
    }

    private async Task LoadAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        await runner.RunAsync(token => Task.Delay(delay, timeProvider, token), cancellationToken);

        if (!cancellationToken.IsCancellationRequested)
        {
            await rowSelection.SearchAsync(() => LoadRowsAsync(cancellationToken));
        }
    }

    private async Task LoadRowsAsync(CancellationToken cancellationToken)
    {
        _pageCancellation?.Dispose();
        _pageCancellation = null;
        var isReplaced = false;

        if (section.CanLoad(Content.DocumentIds))
        {
            await runner.ReadAsync(async token => isReplaced = await LoadFirstLevelAsync(Content, token), cancellationToken);
        }

        if (!cancellationToken.IsCancellationRequested)
        {
            _pageCancellation ??= new RequestCancellation();
            LoadVisiblePages();
            await runner.RunAsync(token => rowSelection.SelectAppearedRowsAsync(shouldBringIntoView: isReplaced, token), cancellationToken);
        }
    }

    /// <summary>
    ///     Replaces the first level together with the visible rows below it.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result is <see langword="true" /> if the control scrolls to the open objects in the new rows; otherwise, <see langword="false" />.
    /// </returns>
    private async Task<bool> LoadFirstLevelAsync(TreeContent content, CancellationToken cancellationToken)
    {
        var hasOtherDocuments = !content.DocumentIds.SequenceEqual(tree.Content.DocumentIds);
        var hasOtherRoots = content.SearchText != tree.Content.SearchText || content.Grouping != tree.Content.Grouping || !tree.HasFirstLevel;
        var isReplaced = content.IsSearch || hasOtherRoots;

        using var pages = reader.CreatePages();
        var (path, foundRows) = await ReadLevelsAsync(content, hasOtherRoots, pages, cancellationToken);
        var hasPreviousObjects = ReplaceFirstLevel(content, path, hasOtherRoots, pages);

        if (foundRows is not null)
        {
            rowSelection.Show(foundRows with { ShouldBringIntoView = !hasPreviousObjects });
        }
        else
        {
            rowSelection.ClearRows(hasOtherRows: isReplaced || hasOtherDocuments);
        }

        rowSelection.SelectNextRow();

        return isReplaced && !content.IsSearch && !hasPreviousObjects;
    }

    /// <summary>
    ///     Reads the first level and the visible rows below it.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the path in the text of the search and the rows of the open objects in the new tree, or <see langword="null" />.
    /// </returns>
    /// <remarks>The previous rows are visible at most during <see cref="ContentDelays.Replacement" />. After this time, the tree shows each page as soon as Revit returns it.</remarks>
    private async Task<(ValuePath? Path, FoundRows? FoundRows)> ReadLevelsAsync(TreeContent content, bool hasOtherRoots, PendingPages pages, CancellationToken cancellationToken)
    {
        FoundRows? foundRows = null;
        var reading = ReadFirstLevelAsync(content, pages, cancellationToken);

        if (tree.HasFirstLevel)
        {
            using var delay = new CancellationTokenSource(ContentDelays.Replacement, timeProvider);
            using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, delay.Token);

            try
            {
                await reading.WaitAsync(waiting.Token);

                if (!hasOtherRoots)
                {
                    await ReadVisiblePagesAsync(pages, waiting.Token);
                }

                foundRows = await ReadVisibleBranchesAsync(hasOtherRoots && !content.IsSearch ? content.Grouping : null, pages, waiting.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                if (!content.IsSearch && (hasOtherRoots || tree.Content.DocumentIds.Except(content.DocumentIds).Any()))
                {
                    tree.Clear();
                }
            }
        }

        return (await reading, foundRows);
    }

    /// <summary>
    ///     Shows the new first level. A search suspends the rows of the tree, and the end of the search returns them.
    /// </summary>
    /// <returns><see langword="true" /> if the tree returned to the rows before the search and the section shows the same objects; otherwise, <see langword="false" />.</returns>
    private bool ReplaceFirstLevel(TreeContent content, ValuePath? path, bool hasOtherRoots, PendingPages pages)
    {
        var isOtherSearch = content.SearchText != tree.Content.SearchText;
        var hasPreviousObjects = false;

        if (content.Grouping != tree.Content.Grouping)
        {
            tree.ClearSuspendedRows();
        }
        else if (!content.IsSearch)
        {
            hasPreviousObjects = tree.Resume() && ReferenceEquals(objectPath.Steps, _suspendedPath);
        }
        else if (!tree.Content.IsSearch)
        {
            tree.Suspend();
            _suspendedPath = objectPath.Steps;
        }

        tree.Content = content;
        Path = path;
        HasNoMatches = content.IsSearch && pages.Roots is [] && path is null;

        if (_canRemoveError)
        {
            _canRemoveError = false;
            runner.CloseError();
        }

        tree.Apply(pages.Take(), hasOtherRoots);

        if (isOtherSearch)
        {
            SearchShown?.Invoke(this, new SearchShownEventArgs(content.IsSearch));
        }

        return hasPreviousObjects;
    }

    /// <summary>
    ///     Reads the first level of the tree or of the result of a search.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the path in the text of the search, or <see langword="null" />.
    /// </returns>
    private async Task<ValuePath?> ReadFirstLevelAsync(TreeContent content, PendingPages pages, CancellationToken cancellationToken)
    {
        var documentExpandedStates = content.IsSearch || tree.Content.IsSearch ? ReadOnlyDictionary<string, bool>.Empty : tree.DocumentExpandedStates;
        var rows = content.IsSearch ? await reader.FindAsync(content.SearchText, skip: 0, cancellationToken) : await reader.ReadRootsAsync(content.Grouping, cancellationToken);
        pages.Add(new LevelPage(ParentId: null, rows));

        if (!content.IsSearch)
        {
            tree.SetExpandedStates(rows.Rows, documentExpandedStates);

            return null;
        }

        tree.Expand(rows.Rows.Where(row => row is { ObjectId: not null, HasChildren: true }));

        return rows.TotalCount <= 1 ? await FindPathAsync(content.SearchText, rows, cancellationToken) : null;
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
        var steps = objectPath.Steps;
        var reading = Task.WhenAll(tree.SelectUnloadedBranches(pages.Roots!).Select(root => pages.ReadAsync(root.RowId, index: 0, cancellationToken)));

        if (grouping is not { } newGrouping || steps.Count == 0)
        {
            await reading;

            return null;
        }

        var search = rowSelection.FindNewRowsAsync(newGrouping, pages, cancellationToken);
        await Task.WhenAll(reading, search);

        return ReferenceEquals(steps, objectPath.Steps) ? await search : null;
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
        return Task.WhenAll(tree.FindOutdatedPages().Select(page => pages.ReadAsync(page.ParentId, page.Index, cancellationToken)));
    }

    /// <summary>
    ///     Finds the path in the text of the search.
    /// </summary>
    /// <remarks>A row with the same name or ID has priority over a path without members and keys.</remarks>
    private async Task<ValuePath?> FindPathAsync(string searchText, TreeRows rows, CancellationToken cancellationToken)
    {
        var isPath = ValuePath.TryParse(searchText, out var path) && (!path.IsName || rows.Rows.Count == 0);

        return isPath && await pathReader.HasStartAsync(path!, cancellationToken) ? path : null;
    }

    private async Task LoadVisiblePagesAsync()
    {
        // The rows of one layout pass become visible one by one, and the last one determines the first page
        await Task.Yield();

        while (_pageCancellation is { Token: { IsCancellationRequested: false } cancellationToken } && tree.FindPendingRow() is { } row)
        {
            if (!await runner.ReadAsync(token => LoadPageAsync(row, token), cancellationToken))
            {
                _pageCancellation?.Dispose();
                _pageCancellation = null;
                _canRemoveError = true;
            }
            else if (tree.FindPendingRow() is null)
            {
                await runner.RunAsync(token => rowSelection.SelectAppearedRowsAsync(shouldBringIntoView: false, token), cancellationToken);
            }
        }
    }
}

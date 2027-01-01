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
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Trees;

namespace RevitLookup.Desktop.Explorer.OpenRows;

/// <summary>
///     Selects the rows that mark the open objects, or the next row after a deletion.
/// </summary>
internal sealed partial class OpenRowSelection : ObservableObject, IDisposable
{
    private readonly OpenObjectPath _path;
    private readonly ExplorerReader _reader;
    private readonly RowFinder _rowFinder;
    private readonly ExplorerTree _tree;

    /// <summary>
    ///     The rows that the tree selects when the list shows their objects, or <see langword="null" />.
    /// </summary>
    private FoundRows? _foundRows;

    /// <summary>
    ///     A value indicating whether another page of the tree can contain a row of the open objects.
    /// </summary>
    private bool _hasMissingRows;

    /// <summary>
    ///     The objects of the selected rows.
    /// </summary>
    private IReadOnlyList<string> _markedIds = [];

    /// <summary>
    ///     The number of the selected rows that mark an open object.
    /// </summary>
    private int _markedRowCount;

    /// <summary>
    ///     The number of the active searches for the rows of the open objects.
    /// </summary>
    private int _searchCount;

    /// <summary>
    ///     Initializes a new instance of the <see cref="OpenRowSelection" /> class.
    /// </summary>
    /// <param name="tree">The rows of the tree.</param>
    /// <param name="reader">The requests of the rows.</param>
    /// <param name="rowFinder">The search for the rows.</param>
    /// <param name="path">The open objects.</param>
    public OpenRowSelection([FromKeyedServices] ExplorerTree tree, [FromKeyedServices] ExplorerReader reader, [FromKeyedServices] RowFinder rowFinder, [FromKeyedServices] OpenObjectPath path)
    {
        _tree = tree;
        _reader = reader;
        _rowFinder = rowFinder;
        _path = path;

        path.PropertyChanged += OnPathPropertyChanged;
    }

    /// <summary>
    ///     An event that is raised when the control must scroll to a row.
    /// </summary>
    public event EventHandler<BringIntoViewRequestedEventArgs>? BringIntoViewRequested;

    /// <summary>
    ///     An event that is raised when the tree has only the row of the element or the document that contains the open object.
    /// </summary>
    /// <remarks>The handlers retain the object of the row, because the row can disappear.</remarks>
    public event EventHandler<OwnerFoundEventArgs>? OwnerFound;

    /// <summary>
    ///     An event that is raised when the selected rows replace the open objects after a deletion.
    /// </summary>
    public event EventHandler? NextRowSelected;

    /// <summary>
    ///     Gets a value indicating whether the tree requests the rows of the open objects.
    /// </summary>
    /// <remarks>The section shows the objects together with their rows.</remarks>
    [ObservableProperty]
    public partial bool IsFindingRows { get; private set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the section shows the previous objects in place of the open ones.
    /// </summary>
    /// <remarks>The tree marks the previous objects until the value is <see langword="false" />.</remarks>
    [ObservableProperty]
    public partial bool IsReplacingObjects { get; set; }

    /// <summary>
    ///     Gets or sets the position whose row the tree selects when it has the content after a deletion, or <see langword="null" />.
    /// </summary>
    public DeletedRowPosition? NextPosition { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the tree has the grouping and the search of <see cref="NextPosition" />.
    /// </summary>
    private bool HasNextPosition => NextPosition is { } position && position.Grouping == _tree.Content.Grouping && position.SearchText == _tree.Content.SearchText;

    /// <summary>
    ///     Opens the objects of a path. A search selects their rows later.
    /// </summary>
    /// <param name="steps">The identifiers of the objects on each step, or an empty list to close the objects.</param>
    public void Open(IReadOnlyList<IReadOnlyList<string>> steps)
    {
        _hasMissingRows = steps.Count > 0;
        _path.Open(steps);
    }

    /// <summary>
    ///     Opens the objects of the rows that are already selected.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="rowCount">The number of the rows.</param>
    public void OpenMarked(IReadOnlyList<string> objectIds, int rowCount)
    {
        _markedIds = objectIds;
        Open(objectIds.Count == 0 ? [] : [objectIds]);
        _markedRowCount = rowCount;
        _hasMissingRows = false;
    }

    /// <summary>
    ///     Adds the rows of the open objects.
    /// </summary>
    /// <param name="rows">The rows with objects.</param>
    public void AddRows(IReadOnlyList<ExplorerRow> rows)
    {
        foreach (var row in rows)
        {
            _rowFinder.Add(row.Content!.ObjectId!, row.Content.RowId);
        }
    }

    /// <summary>
    ///     Removes the added rows after a change of the first level.
    /// </summary>
    /// <param name="hasOtherRows"><see langword="true" /> if the level can contain the rows that the previous one didn't have; otherwise, <see langword="false" />.</param>
    public void ClearRows(bool hasOtherRows)
    {
        _rowFinder.Clear();
        _hasMissingRows |= hasOtherRows || _markedRowCount == 0;
    }

    /// <summary>
    ///     Repeats the search for the rows after the next change of the tree.
    /// </summary>
    public void RepeatSearch()
    {
        _hasMissingRows = true;
    }

    /// <summary>
    ///     Cancels the selection of the next rows before other objects replace the open ones.
    /// </summary>
    public void Cancel()
    {
        NextPosition = null;
        ClearFoundRows();
    }

    /// <summary>
    ///     Runs a search for the rows of the open objects.
    /// </summary>
    /// <param name="search">The function that finds the rows.</param>
    /// <returns>A task that represents the asynchronous search operation.</returns>
    public async Task SearchAsync(Func<Task> search)
    {
        _searchCount++;
        IsFindingRows = true;

        try
        {
            await search.Invoke();
        }
        finally
        {
            _searchCount--;
            IsFindingRows = _searchCount > 0;
        }
    }

    /// <summary>
    ///     Finds the rows of the open objects in a new first level before the tree shows it.
    /// </summary>
    /// <param name="grouping">The grouping of the new level.</param>
    /// <param name="pages">The instance with the new level that receives the other pages.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous search operation.
    ///     The task result contains the rows for <see cref="Show" />.
    /// </returns>
    public Task<FoundRows> FindNewRowsAsync(TreeGrouping grouping, PendingPages pages, CancellationToken cancellationToken)
    {
        _rowFinder.Clear();

        return _rowFinder.FindAsync(() => _path.ReadSelectedObjectsAsync(cancellationToken), grouping, pages, cancellationToken);
    }

    /// <summary>
    ///     Finds and selects the rows of the open objects.
    /// </summary>
    /// <param name="describe">A function that returns the open objects.</param>
    /// <param name="shouldBringIntoView"><see langword="true" /> if the control scrolls to the first row; otherwise, <see langword="false" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous search operation.</returns>
    /// <remarks>If the tree isn't loaded, its loading selects the rows.</remarks>
    public async Task SelectRowsAsync(Func<Task<IReadOnlyList<InspectedObject>>> describe, bool shouldBringIntoView, CancellationToken cancellationToken)
    {
        if (!_tree.HasFirstLevel || _path.Steps.Count == 0)
        {
            return;
        }

        var pages = _reader.CreatePages();

        try
        {
            var finding = _rowFinder.FindAsync(describe, _tree.RowGrouping, pages, cancellationToken);

            if (!finding.IsCompleted && !IsReplacingObjects)
            {
                ClearClosedRows();
            }

            var foundRows = await finding;
            cancellationToken.ThrowIfCancellationRequested();
            Show(foundRows with { ShouldBringIntoView = shouldBringIntoView });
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
    /// <param name="shouldBringIntoView"><see langword="true" /> if the control scrolls to the first row; otherwise, <see langword="false" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous search operation.</returns>
    /// <remarks>
    ///     A change of the objects cancels the requests, because it finds the rows of the next objects itself.
    ///     After a deletion from this window, <see cref="SelectNextRow" /> replaces the open objects.
    /// </remarks>
    public async Task SelectAppearedRowsAsync(bool shouldBringIntoView, CancellationToken cancellationToken)
    {
        if (HasNextPosition || (!_hasMissingRows && _tree.SelectedRows.Count >= _markedRowCount))
        {
            return;
        }

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _path.RequestToken);

        try
        {
            await SelectRowsAsync(() => _path.ReadSelectedObjectsAsync(cancellation.Token), shouldBringIntoView, cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
        }
    }

    /// <summary>
    ///     Selects the rows of the open objects when the section shows the objects.
    /// </summary>
    /// <param name="foundRows">The rows. The instance becomes the owner of their pages.</param>
    public void Show(FoundRows foundRows)
    {
        ClearFoundRows();
        _foundRows = foundRows;

        if (foundRows.Owner is { } owner && _path.Steps.Count == 1)
        {
            OwnerFound?.Invoke(this, new OwnerFoundEventArgs(owner));
        }

        if (!IsReplacingObjects)
        {
            SelectFoundRows();
        }
    }

    /// <summary>
    ///     Updates the rows of the open objects after the tree received a page.
    /// </summary>
    public void Update()
    {
        _rowFinder.Describe(_path.SelectedObjects);
        SelectNextRow();
    }

    /// <summary>
    ///     Selects the row at the position of the deleted one when the tree has the content after the deletion.
    /// </summary>
    public void SelectNextRow()
    {
        if (!HasNextPosition || FindOutdatedRow() is not null)
        {
            return;
        }

        if (_tree.SelectedRows.Count == 0 && _tree.FindRow(NextPosition!.Path) is { } row)
        {
            _tree.Select([row]);
        }

        NextRowSelected?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Finds a selected row or the next row whose content was read before the deletion.
    /// </summary>
    /// <returns>The row, or <see langword="null" /> if <see cref="SelectNextRow" /> requires no other content.</returns>
    public ExplorerRow? FindOutdatedRow()
    {
        return HasNextPosition ? _tree.SelectedRows.Append(_tree.FindRow(NextPosition!.Path)).FirstOrDefault(static row => row is { IsLoaded: false } or { IsOutdated: true }) : null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        ClearFoundRows();
    }

    private void SelectFoundRows()
    {
        if (_foundRows is not { } foundRows)
        {
            ClearClosedRows();
            return;
        }

        _foundRows = null;
        _tree.Apply(foundRows.Pages.Take(), hasOtherRoots: false);

        var rows = _tree.FindRows([..foundRows.Rows.Select(foundRow => foundRow.RowId)]);

        if (rows.Count < foundRows.Rows.Count || foundRows.Grouping != _tree.RowGrouping)
        {
            ClearClosedRows();
            return;
        }

        foreach (var (row, foundRow) in rows.Zip(foundRows.Rows))
        {
            row.Object = foundRow.Object ?? row.Object;
        }

        _rowFinder.Describe(_path.SelectedObjects);
        _tree.Select(rows);
        _markedIds = foundRows.ObjectIds;
        _markedRowCount = rows.Count;
        _hasMissingRows = foundRows.HasMissingRows;

        if (foundRows.ShouldBringIntoView && rows.Count > 0)
        {
            BringIntoViewRequested?.Invoke(this, new BringIntoViewRequestedEventArgs(_tree.ExpandParents(rows)));
        }
    }

    /// <summary>
    ///     Clears the selection if its rows mark no object of the open path.
    /// </summary>
    private void ClearClosedRows()
    {
        if (_path.Steps.Count > 0 && !_path.Steps.Any(objectIds => objectIds.SequenceEqual(_markedIds)))
        {
            _tree.Select([]);
            _markedIds = [];
            _markedRowCount = 0;
        }
    }

    private void ClearFoundRows()
    {
        _foundRows?.Pages.Dispose();
        _foundRows = null;
    }

    private void OnPathPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(OpenObjectPath.SelectedObjects))
        {
            _rowFinder.Describe(_path.SelectedObjects);
        }
    }

    partial void OnIsReplacingObjectsChanged(bool value)
    {
        if (!value)
        {
            SelectFoundRows();
        }
    }
}

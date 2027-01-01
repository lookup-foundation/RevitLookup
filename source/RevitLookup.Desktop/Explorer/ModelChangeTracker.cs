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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Desktop.Explorer.OpenRows;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Reads the tree and the open objects again after each change of the model.
/// </summary>
internal sealed class ModelChangeTracker : IDisposable
{
    private readonly LevelLoader _loader;
    private readonly ObjectNavigator _navigator;
    private readonly OpenObjectPath _objectPath;
    private readonly TreeRefreshSchedule _refreshSchedule;
    private readonly OpenRowSelection _rowSelection;
    private readonly RequestRunner _runner;
    private readonly ExplorerSection _section;
    private readonly RevitSession _session;
    private readonly ExplorerTree _tree;

    /// <summary>
    ///     The search for the open objects after a deletion from this window. The task result contains the position of their row if Revit deleted all of them.
    /// </summary>
    private Task<DeletedRowPosition?>? _deletionCheck;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ModelChangeTracker" /> class.
    /// </summary>
    /// <param name="section">The section with the tree.</param>
    /// <param name="session">The session that reports the changes of the model.</param>
    /// <param name="tree">The rows of the tree.</param>
    /// <param name="objectPath">The open objects.</param>
    /// <param name="rowSelection">The rows that mark the open objects.</param>
    /// <param name="loader">The loading of the rows.</param>
    /// <param name="navigator">The navigator that replaces the open objects.</param>
    /// <param name="runner">The runner of the requests, which shows their errors.</param>
    /// <param name="timeProvider">The clock of the updates.</param>
    public ModelChangeTracker([FromKeyedServices] ExplorerSection section, RevitSession session, [FromKeyedServices] ExplorerTree tree, [FromKeyedServices] OpenObjectPath objectPath, [FromKeyedServices] OpenRowSelection rowSelection, [FromKeyedServices] LevelLoader loader, [FromKeyedServices] ObjectNavigator navigator, [FromKeyedServices] RequestRunner runner, TimeProvider timeProvider)
    {
        _section = section;
        _session = session;
        _tree = tree;
        _objectPath = objectPath;
        _rowSelection = rowSelection;
        _loader = loader;
        _navigator = navigator;
        _runner = runner;
        _refreshSchedule = new TreeRefreshSchedule(timeProvider, UpdateAsync);

        navigator.ObjectsChanging += OnNavigatorObjectsChanging;

        if (section.HasDocuments)
        {
            session.ModelChanged += OnSessionModelChanged;
        }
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

    /// <inheritdoc />
    public void Dispose()
    {
        _session.ModelChanged -= OnSessionModelChanged;
        _refreshSchedule.Dispose();
    }

    /// <summary>
    ///     Reads the rows and compares the open objects with the model after its change.
    /// </summary>
    private async Task UpdateAsync()
    {
        if (!_loader.IsWindowVisible)
        {
            _loader.DeferLoading();
            return;
        }

        var objectToken = _objectPath.RequestToken;
        var deletedRowPosition = await FindDeletedRowPositionAsync();

        if (deletedRowPosition is null)
        {
            await CheckObjectsAsync();
        }

        await _loader.WaitAsync();
        _tree.Invalidate();
        _rowSelection.NextPosition = objectToken.IsCancellationRequested ? null : deletedRowPosition;
        await _loader.ReloadAsync();
        await _loader.WaitAsync();
        await _runner.RunAsync(_loader.LoadNextRowAsync, _objectPath.RequestToken);

        if (_rowSelection.NextPosition is not null)
        {
            _rowSelection.NextPosition = null;
            _navigator.Refresh();
        }
    }

    /// <summary>
    ///     Waits for the running deletion from this window.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the position of the deleted row once for each deletion, or <see langword="null" />.
    /// </returns>
    private async Task<DeletedRowPosition?> FindDeletedRowPositionAsync()
    {
        DeletedRowPosition? position = null;

        while (_deletionCheck is { } check)
        {
            position = await check;
            _deletionCheck = _deletionCheck == check ? null : _deletionCheck;
        }

        return position;
    }

    /// <summary>
    ///     Determines whether a deletion removed all open objects.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the position of the first selected row before the deletion, or <see langword="null" /> if the tree doesn't select the next row.
    /// </returns>
    private async Task<DeletedRowPosition?> CheckDeletionAsync(Task deletion)
    {
        var position = new DeletedRowPosition(_tree.GetSelectedPath(), _tree.Content.Grouping, _tree.Content.SearchText);
        var objectToken = _objectPath.RequestToken;
        var hasObjects = true;

        await Task.WhenAny(deletion);

        if (deletion.IsCompletedSuccessfully && position.Path.Count > 0 && _section.HasDocuments && _loader.IsWindowVisible)
        {
            await _runner.RunAsync(async token => hasObjects = await _objectPath.HasRemainingObjectsAsync(_loader.Content.Grouping, token), objectToken);
        }

        return hasObjects ? null : position;
    }

    /// <summary>
    ///     Finds the open objects that Revit deleted or returned.
    /// </summary>
    private async Task CheckObjectsAsync()
    {
        await _navigator.WaitAsync();

        if (!_objectPath.IsObserved)
        {
            return;
        }

        await _runner.RunAsync(async token =>
        {
            if (await _objectPath.HasOtherObjectsAsync(_loader.Content.Grouping, token))
            {
                _objectPath.SelectedObjects = await _objectPath.ReadObjectsAsync(_objectPath.ObjectIds, token);
                _rowSelection.RepeatSearch();
            }
        }, _objectPath.RequestToken);
    }

    private void OnNavigatorObjectsChanging(object? sender, EventArgs eventArgs)
    {
        _deletionCheck = null;
    }

    private void OnSessionModelChanged(object? sender, EventArgs eventArgs)
    {
        _refreshSchedule.Report();
    }
}

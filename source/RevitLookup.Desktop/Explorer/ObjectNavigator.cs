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
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer.OpenRows;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Replaces the objects that the section shows and selects their rows.
/// </summary>
/// <remarks>Each change cancels the requests of the previous one.</remarks>
internal sealed partial class ObjectNavigator : ObservableObject
{
    private readonly LevelLoader _loader;
    private readonly OpenObjectPath _objectPath;
    private readonly OpenObjects _openObjects;
    private readonly PathReader _pathReader;
    private readonly ExplorerReader _reader;
    private readonly OpenRowSelection _rowSelection;
    private readonly RequestRunner _runner;
    private readonly ExplorerSection _section;
    private readonly ExplorerTree _tree;

    /// <summary>
    ///     The last change that <see cref="OpenAsync" /> started.
    /// </summary>
    private Task _opening = Task.CompletedTask;

    /// <summary>
    ///     The last change that <see cref="OpenRequestedAsync" /> started.
    /// </summary>
    private Task _requestedOpening = Task.CompletedTask;

    /// <summary>
    ///     The last change that <see cref="ShowAsync" /> started.
    /// </summary>
    private Task _showing = Task.CompletedTask;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ObjectNavigator" /> class.
    /// </summary>
    /// <param name="section">The section with the tree.</param>
    /// <param name="tree">The rows of the tree.</param>
    /// <param name="reader">The requests of the branches and of the section of an object.</param>
    /// <param name="pathReader">The reader of a path.</param>
    /// <param name="objectPath">The open objects.</param>
    /// <param name="rowSelection">The rows that mark the open objects.</param>
    /// <param name="loader">The loading of the rows.</param>
    /// <param name="runner">The runner of the requests, which shows their errors.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    public ObjectNavigator([FromKeyedServices] ExplorerSection section, [FromKeyedServices] ExplorerTree tree, [FromKeyedServices] ExplorerReader reader, [FromKeyedServices] PathReader pathReader, [FromKeyedServices] OpenObjectPath objectPath, [FromKeyedServices] OpenRowSelection rowSelection, [FromKeyedServices] LevelLoader loader, [FromKeyedServices] RequestRunner runner, OpenObjects openObjects)
    {
        _section = section;
        _tree = tree;
        _reader = reader;
        _pathReader = pathReader;
        _objectPath = objectPath;
        _rowSelection = rowSelection;
        _loader = loader;
        _runner = runner;
        _openObjects = openObjects;

        tree.SelectionChanged += OnTreeSelectionChanged;
        rowSelection.NextRowSelected += OnRowSelectionNextRowSelected;
    }

    /// <summary>
    ///     An event that is raised before other objects replace the open ones.
    /// </summary>
    public event EventHandler? ObjectsChanging;

    /// <summary>
    ///     An event that is raised when a person opens a path to a value in this section.
    /// </summary>
    /// <remarks>The handlers retain the objects of the path, because the navigator releases them after the event.</remarks>
    public event EventHandler<PathOpenedEventArgs>? PathOpened;

    /// <summary>
    ///     An event that is raised when the navigator finds the section with the objects of a command, or when another section contains the first object of a path.
    /// </summary>
    /// <remarks>The handlers retain the objects, because the navigator releases them after the event.</remarks>
    public event EventHandler<SectionFoundEventArgs>? SectionFound;

    /// <summary>
    ///     An event that is raised when a section shows the value at a path.
    /// </summary>
    /// <remarks>The event follows <see cref="PathOpened" /> or <see cref="SectionFound" />.</remarks>
    public event EventHandler? PathShown;

    /// <summary>
    ///     Gets a value indicating whether the navigator requests the objects that replace <see cref="OpenObjectPath.ObjectIds" />, or compares them with the open ones.
    /// </summary>
    /// <remarks>The section reads the open objects after these requests.</remarks>
    [ObservableProperty]
    public partial bool IsFindingObjects { get; private set; }

    /// <summary>
    ///     Gets the last change of the open objects or of their descriptions.
    /// </summary>
    public Task Change { get; private set; } = Task.CompletedTask;

    /// <summary>
    ///     Gets a value indicating whether the navigator opens objects that Revit returned.
    /// </summary>
    public bool IsOpening => !_opening.IsCompleted || !_requestedOpening.IsCompleted;

    /// <summary>
    ///     Opens objects that Revit returned for this window, and selects their rows.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>The caller can release the objects after the call.</remarks>
    public Task OpenAsync(IReadOnlyList<string> objectIds)
    {
        _openObjects.Add(objectIds);

        _opening = ChangeAsync(token => SelectRowsAsync(() => _rowSelection.Open([objectIds]), shouldBringIntoView: true, token));

        _openObjects.Release(objectIds);

        return _opening;
    }

    /// <summary>
    ///     Opens the objects that a command of Revit requested, or finds the other section that contains them.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>The previous objects remain open until Revit describes the first of the requested ones, whose path states the section.</remarks>
    public Task OpenRequestedAsync(IReadOnlyList<string> objectIds)
    {
        _requestedOpening = OpenInFoundSectionAsync(objectIds);

        return _requestedOpening;
    }

    /// <summary>
    ///     Selects the rows of objects that a person opened in the list of members.
    /// </summary>
    /// <param name="steps">The identifiers of the objects on each step of the path.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>If the last object of the path has no row, the tree marks the nearest object before it that has one.</remarks>
    public Task ShowAsync(IReadOnlyList<IReadOnlyList<string>> steps)
    {
        var isOther = !_objectPath.ObjectIds.SequenceEqual(steps.LastOrDefault() ?? []);
        _showing = ChangeAsync(token => SelectRowsAsync(() => _rowSelection.Open(steps), isOther, token));

        return _showing;
    }

    /// <summary>
    ///     Opens the selection of Revit.
    /// </summary>
    /// <param name="objectIds">The identifiers of the selected objects.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>
    ///     The section reads the objects before Revit describes them.
    ///     If the selection has the same number of objects and their descriptions show the same objects, the section returns to its open path.
    /// </remarks>
    public Task OpenSelectionAsync(IReadOnlyList<string> objectIds)
    {
        if (!_objectPath.HasDescriptions || _objectPath.ObjectIds.Count != objectIds.Count)
        {
            return ChangeAsync(token => SelectRowsAsync(() => _rowSelection.Open([objectIds]), shouldBringIntoView: true, token));
        }

        return ChangeAsync(token => _rowSelection.SearchAsync(async () =>
        {
            var previousSteps = _objectPath.Steps;
            var previousObjects = _objectPath.SelectedObjects;
            var retainedIds = _openObjects.Retain(_objectPath.ObjectIds);

            try
            {
                IsFindingObjects = true;
                var reading = _objectPath.ReadObjectsAsync(objectIds, token);
                _rowSelection.Open([objectIds]);
                var objects = await reading;

                if (objects.HasSameObjects(previousObjects))
                {
                    _rowSelection.Open(previousSteps);
                }
                else
                {
                    _rowSelection.Open([[..objects.Select(openObject => openObject.ObjectId)]]);
                    _objectPath.SelectedObjects = objects;
                }

                IsFindingObjects = false;
                await _rowSelection.SelectRowsAsync(() => _objectPath.ReadSelectedObjectsAsync(token), shouldBringIntoView: true, token);
            }
            finally
            {
                _openObjects.Release(retainedIds);
            }
        }));
    }

    /// <summary>
    ///     Opens a branch and selects its row.
    /// </summary>
    /// <param name="group">The branch.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task OpenGroupAsync(ObjectGroup group)
    {
        return ChangeAsync(async token =>
        {
            IsFindingObjects = true;
            await OpenBranchAsync([new TreeRow { RowId = group.RowId, Name = group.Name, HasChildren = group.ObjectCount > 0 }], isSelected: false, token);
            await _rowSelection.SearchAsync(() => _rowSelection.SelectRowsAsync(() => _objectPath.ReadSelectedObjectsAsync(token), shouldBringIntoView: true, token));
        });
    }

    /// <summary>
    ///     Opens the objects of the selected rows.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task OpenSelectedRowsAsync()
    {
        return ChangeAsync(async token =>
        {
            var rows = _tree.SelectedRows;

            foreach (var row in rows)
            {
                if (!row.IsLoaded && _tree.Contains(row))
                {
                    IsFindingObjects = true;
                    await _loader.LoadPageAsync(row, token);
                }
            }

            if (rows.Any(row => row.Content is { ObjectId: null }))
            {
                IsFindingObjects = true;
                await OpenBranchAsync([..rows.Where(row => row.Content is not null && !HasSelectedParent(row, rows)).Select(row => row.Content!)], isSelected: true, token);
                return;
            }

            var objectRows = rows.Where(row => row.Content?.ObjectId is not null).ToArray();
            _rowSelection.OpenMarked([..objectRows.Select(row => row.Content!.ObjectId!)], objectRows.Length);
            IsFindingObjects = false;

            _rowSelection.AddRows(objectRows);
            var objects = await _objectPath.ReadObjectsAsync(_objectPath.ObjectIds, token);
            ExplorerTree.Describe(objectRows, objects);
            _objectPath.SelectedObjects = objects;
        });
    }

    /// <summary>
    ///     Opens the object of a selected row that marks a value of this object.
    /// </summary>
    /// <param name="row">The row that a person clicked.</param>
    /// <remarks>A click on another row changes the selection, and the section opens the object without this method.</remarks>
    public void OpenOwner(ExplorerRow row)
    {
        if (_tree.SelectedRows.Contains(row) && row is { Content.ObjectId: { } objectId, Object: { } owner } && !_objectPath.ObjectIds.Contains(objectId) && _objectPath.SelectedObjects.All(selectedObject => !selectedObject.Identity.Equals(owner.Identity)))
        {
            _ = OpenSelectedRowsAsync();
        }
    }

    /// <summary>
    ///     Opens the value at a path in the section that contains its first object.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task OpenPathAsync(ValuePath path, CancellationToken cancellationToken)
    {
        IsFindingObjects = true;

        await _runner.RunAsync(async token =>
        {
            using var resolvedPath = await _pathReader.ReadAsync(path, token);

            if (resolvedPath is null)
            {
                _runner.ShowError("Only a part of the path exists in this model.");
                return;
            }

            var section = await _reader.FindSectionAsync(resolvedPath.Start, token);
            token.ThrowIfCancellationRequested();

            if (section == _section.Section)
            {
                PathOpened?.Invoke(this, new PathOpenedEventArgs(resolvedPath));
            }
            else
            {
                SectionFound?.Invoke(this, new SectionFoundEventArgs(section) { Path = resolvedPath });
            }

            PathShown?.Invoke(this, EventArgs.Empty);
        }, cancellationToken);

        IsFindingObjects = false;
    }

    /// <summary>
    ///     Reads the open objects again. The objects of a branch can have another number after the reading.
    /// </summary>
    public void Refresh()
    {
        if (_objectPath.Branch is { } branch && _tree.FindRows(branch.RowIds) is { Count: > 0 } rows)
        {
            TreeRow[] branchRows = [..rows.Select(row => row.Content!)];
            _ = ChangeAsync(token => OpenBranchAsync(branchRows, isSelected: true, token));
        }
        else
        {
            ReloadObjects();
        }
    }

    /// <summary>
    ///     Reads the descriptions of the open objects again without the rows of the tree.
    /// </summary>
    /// <remarks>The method does nothing in a hidden window and while the navigator opens other objects.</remarks>
    public void ReloadObjects()
    {
        if (_loader.IsWindowVisible && _objectPath.ObjectIds.Count > 0 && _objectPath.Branch is null && !IsOpening && _showing.IsCompleted)
        {
            var reading = _runner.RunAsync(ReadDescriptionsAsync, _objectPath.RequestToken);
            Change = Task.WhenAll(Change, reading);
        }
    }

    /// <summary>
    ///     Waits until <see cref="OpenObjectPath.SelectedObjects" /> describes the objects that the section shows.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public async Task WaitAsync()
    {
        while (!Change.IsCompleted)
        {
            await Change;
        }
    }

    /// <summary>
    ///     Replaces the pending change of the open objects.
    /// </summary>
    private Task ChangeAsync(Func<CancellationToken, Task> change)
    {
        _objectPath.CancelRequests();
        ObjectsChanging?.Invoke(this, EventArgs.Empty);
        _rowSelection.Cancel();
        Change = ChangeAsync(change, _objectPath.RequestToken);

        return Change;
    }

    private async Task ChangeAsync(Func<CancellationToken, Task> change, CancellationToken cancellationToken)
    {
        await _runner.RunAsync(change, cancellationToken);

        if (!cancellationToken.IsCancellationRequested)
        {
            IsFindingObjects = false;
        }
    }

    private async Task OpenInFoundSectionAsync(IReadOnlyList<string> objectIds)
    {
        _openObjects.Add(objectIds);

        await ChangeAsync(token => _rowSelection.SearchAsync(async () =>
        {
            var section = _section.Section;
            IReadOnlyList<InspectedObject> objects = [];

            try
            {
                IsFindingObjects = true;
                objects = await _objectPath.ReadObjectsAsync([objectIds[0]], token);

                if (objects is [var firstObject])
                {
                    section = await _reader.FindSectionAsync(firstObject, token);
                }

                token.ThrowIfCancellationRequested();
            }
            finally
            {
                if (!token.IsCancellationRequested)
                {
                    OpenInSection(section, objectIds, objects);
                }
            }

            IsFindingObjects = false;
            await SelectRowsAsync(static () => { }, shouldBringIntoView: section == _section.Section, token);
        }));

        _openObjects.Release(objectIds);
    }

    private void OpenInSection(Section section, IReadOnlyList<string> objectIds, IReadOnlyList<InspectedObject> objects)
    {
        if (section == _section.Section)
        {
            _rowSelection.Open([objectIds]);

            if (objects.Count == objectIds.Count)
            {
                _objectPath.SelectedObjects = objects;
            }
        }

        SectionFound?.Invoke(this, new SectionFoundEventArgs(section) { ObjectIds = objectIds });
    }

    private async Task OpenBranchAsync(IReadOnlyList<TreeRow> rows, bool isSelected, CancellationToken cancellationToken)
    {
        var branch = await _reader.ReadBranchAsync(rows, cancellationToken);
        _objectPath.SetBranch(branch);

        if (isSelected)
        {
            _rowSelection.OpenMarked(branch.ObjectIds, _tree.SelectedRows.Count);
        }
        else
        {
            _rowSelection.Open(branch.ObjectIds.Count == 0 ? [] : [branch.ObjectIds]);
        }

        _objectPath.SelectedObjects = [];
        IsFindingObjects = false;
        _openObjects.Release(branch.ObjectIds);
    }

    private static bool HasSelectedParent(ExplorerRow row, IReadOnlyList<ExplorerRow> selectedRows)
    {
        for (var parent = row.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent.Content is { ObjectId: null } && selectedRows.Contains(parent))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     Opens objects, describes them, and selects their rows.
    /// </summary>
    /// <remarks>
    ///     If the tree isn't loaded, its loading selects the rows.
    ///     Several objects open together with their rows before Revit describes all of them.
    /// </remarks>
    private async Task SelectRowsAsync(Action open, bool shouldBringIntoView, CancellationToken cancellationToken)
    {
        var description = Task.CompletedTask;

        await _rowSelection.SearchAsync(() =>
        {
            open.Invoke();

            var reading = _objectPath.ReadSelectedObjectsAsync(cancellationToken);
            description = ShowDescriptionsAsync(reading);
            var search = _rowSelection.SelectRowsAsync(() => reading, shouldBringIntoView, cancellationToken);

            return _objectPath.ObjectIds.Count == 1 ? Task.WhenAll(description, search) : search;
        });

        await description;
    }

    private async Task ShowDescriptionsAsync(Task<IReadOnlyList<InspectedObject>> reading)
    {
        _objectPath.SelectedObjects = await reading;
    }

    private async Task ReadDescriptionsAsync(CancellationToken cancellationToken)
    {
        var objectIds = _objectPath.ObjectIds;
        var objects = await _objectPath.ReadObjectsAsync(objectIds, cancellationToken);

        if (ReferenceEquals(_objectPath.ObjectIds, objectIds))
        {
            _objectPath.SelectedObjects = objects;
        }
    }

    private void OnTreeSelectionChanged(object? sender, EventArgs eventArgs)
    {
        _ = OpenSelectedRowsAsync();
    }

    private void OnRowSelectionNextRowSelected(object? sender, EventArgs eventArgs)
    {
        _ = OpenSelectedRowsAsync();
    }
}

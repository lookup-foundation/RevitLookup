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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Objects;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;
using TreeDataGrid.Abstractions.Selection;

namespace RevitLookup.Desktop.Explorer.Rows;

/// <summary>
///     Represents the rows of the tree with the expanded branches and the selected rows.
/// </summary>
/// <remarks>
///     <para><see cref="LevelLoader" /> loads the pages of a level in any order. <see cref="FindPendingRow" /> names the next page.</para>
///     <para>The tree owns the objects of its rows and releases them together with the content of the rows.</para>
/// </remarks>
internal sealed class ExplorerTree : IDisposable
{
    /// <summary>
    ///     The key of the presentation that draws a row.
    /// </summary>
    public const string RowPresentationKey = "ExplorerRow";

    private readonly Dictionary<string, bool> _expandedStates = [];
    private readonly OpenObjects _openObjects;
    private readonly List<ExplorerRow> _visibleRows = [];
    private bool _isUpdating;

    /// <summary>
    ///     The first level that the result of a search replaces, or <see langword="null" />.
    /// </summary>
    private SuspendedLevel? _suspendedLevel;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ExplorerTree" /> class.
    /// </summary>
    /// <param name="openObjects">The objects that the windows opened.</param>
    public ExplorerTree(OpenObjects openObjects)
    {
        _openObjects = openObjects;
        Source = new HierarchicalTreeDataGridSource<ExplorerRow>(Root.Children)
        {
            Columns =
            {
                new HierarchicalExpanderColumn<ExplorerRow>(new TemplateColumn<ExplorerRow>(header: null, RowPresentationKey, GridLength.Star), row => row.Children)
            }
        };

        Source.RowExpanded += OnSourceRowExpanded;
        Source.RowCollapsed += OnSourceRowCollapsed;
        Selection.SingleSelect = false;
        Selection.SelectionChanged += OnSelectionChanged;
    }

    /// <summary>
    ///     An event that is raised when a person selects other rows.
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    ///     An event that is raised before a level receives other rows.
    /// </summary>
    /// <remarks>The control assigns its elements to other rows after the event.</remarks>
    public event EventHandler? LevelReplacing;

    /// <summary>
    ///     Gets the source of the control.
    /// </summary>
    public HierarchicalTreeDataGridSource<ExplorerRow> Source { get; }

    /// <summary>
    ///     Gets the invisible row that contains the first level.
    /// </summary>
    public ExplorerRow Root { get; } = new(parent: null, index: 0);

    /// <summary>
    ///     Gets or sets the search, the grouping, and the documents of the loaded rows.
    /// </summary>
    public TreeContent Content { get; set; } = new();

    /// <summary>
    ///     Gets the grouping of the loaded rows, or <see langword="null" /> for the result of a search.
    /// </summary>
    public TreeGrouping? RowGrouping => Content.IsSearch ? null : Content.Grouping;

    /// <summary>
    ///     Gets the selected rows in their order.
    /// </summary>
    public IReadOnlyList<ExplorerRow> SelectedRows => [..Selection.SelectedItems.OfType<ExplorerRow>()];

    /// <summary>
    ///     Gets a value indicating whether the first level is loaded.
    /// </summary>
    public bool HasFirstLevel => Root.TotalCount is not null;

    /// <summary>
    ///     Gets or sets the vertical offset that the control had before a search, or <see langword="null" /> if the tree shows no result of a search.
    /// </summary>
    public double? SuspendedOffset { get; set; }

    /// <summary>
    ///     Gets or sets the identifier of the document whose row is expanded until a person collapses it, or <see langword="null" />.
    /// </summary>
    public string? ExpandedDocumentId { get; set; }

    /// <summary>
    ///     Gets the state of the rows of the documents that the tree or a person expanded or collapsed.
    /// </summary>
    /// <value>The identifiers of the documents, with <see langword="true" /> for an expanded row.</value>
    public IReadOnlyDictionary<string, bool> DocumentExpandedStates => Root.Children
        .Select(row => row.Content)
        .OfType<TreeRow>()
        .Where(row => row.DocumentId is not null && _expandedStates.ContainsKey(row.RowId))
        .ToDictionary(row => row.DocumentId!, row => _expandedStates[row.RowId]);

    /// <summary>
    ///     Gets the loaded rows of the expanded and the collapsed branches.
    /// </summary>
    public IEnumerable<ExplorerRow> LoadedRows => GetLoadedRows(Root);

    private ITreeDataGridRowSelectionModel<ExplorerRow> Selection => Source.RowSelection!;

    /// <summary>
    ///     Adds pages of several levels.
    /// </summary>
    /// <param name="pages">The pages in any order. The tree becomes the owner of their objects.</param>
    /// <param name="hasOtherRoots"><see langword="true" /> if the first level belongs to another grouping or to another search; <see langword="false" /> if it has the same rows after a change of the model.</param>
    /// <remarks>The tree ignores a page if it has no row above it.</remarks>
    public void Apply(IReadOnlyList<LevelPage> pages, bool hasOtherRoots)
    {
        var remainingPages = pages.ToList();
        var isChanged = true;

        while (isChanged)
        {
            var parents = LoadedRows.DistinctBy(row => row.Content!.RowId).ToDictionary(row => row.Content!.RowId);
            isChanged = false;

            foreach (var page in remainingPages.ToArray())
            {
                if ((page.ParentId is { } parentId ? parents.GetValueOrDefault(parentId) : Root) is { } parent && Contains(parent))
                {
                    remainingPages.Remove(page);
                    Apply(parent, page.Rows, hasOtherRows: hasOtherRoots && parent == Root);
                    isChanged = true;
                }
            }
        }

        Release(remainingPages.SelectMany(page => page.Rows.Rows));
    }

    /// <summary>
    ///     Adds a page of a level.
    /// </summary>
    /// <param name="parent">The row above the level.</param>
    /// <param name="page">The page, or all rows of the first level. The tree becomes the owner of its objects.</param>
    /// <param name="hasOtherRows"><see langword="true" /> to remove the previous rows of the other pages; otherwise, <see langword="false" />.</param>
    /// <remarks>
    ///     <para>If the number of rows or their identifiers changed, the other pages of the level show their previous rows until they load again.</para>
    ///     <para>If the page has fewer rows than requested, the tree removes the rows without content.</para>
    /// </remarks>
    public void Apply(ExplorerRow parent, TreeRows page, bool hasOtherRows = false)
    {
        Update(() =>
        {
            var selectedRows = SelectedRows;
            var pageSize = Math.Max(ExplorerReader.PageSize, page.Rows.Count);
            var previousContent = GetContent(parent.Children);
            var pageRows = FindPageRows(parent, page, pageSize) ?? ReplaceLevel(parent, page, pageSize, hasOtherRows);

            for (var index = 0; index < page.Rows.Count; index++)
            {
                pageRows[index].Load(page.Rows[index]);
            }

            if (page.Rows.Count < pageRows.Length)
            {
                ReplaceChildren(parent, [..parent.Children.Except(pageRows.Skip(page.Rows.Count))], page.TotalCount);
            }

            RestoreExpandedStates(parent);
            RestoreSelection(selectedRows);
            Release(previousContent.Except<TreeRow>(GetContent(parent.Children), ReferenceEqualityComparer.Instance));
        });
    }

    /// <summary>
    ///     Removes the content of all rows.
    /// </summary>
    public void Clear()
    {
        var previousContent = GetContent(Root.Children);

        Update(() =>
        {
            Root.Unload();
            Source.Items = Root.Children;
        });

        Release(previousContent);
    }

    /// <summary>
    ///     Removes the first level. The next call of <see cref="Resume" /> returns its rows and the state of the branches.
    /// </summary>
    /// <remarks>The caller then adds the result of a search.</remarks>
    public void Suspend()
    {
        if (Root.TotalCount is { } totalCount)
        {
            _suspendedLevel = new SuspendedLevel(Root.Children, totalCount, _expandedStates.ToArray());
            Root.Unload();
        }
    }

    /// <summary>
    ///     Replaces the result of a search with the rows that the tree had before it.
    /// </summary>
    /// <returns><see langword="true" /> if the tree has the previous rows; otherwise, <see langword="false" />.</returns>
    public bool Resume()
    {
        if (_suspendedLevel is not { } level)
        {
            return false;
        }

        var previousContent = GetContent(Root.Children);
        _suspendedLevel = null;
        _expandedStates.Clear();

        foreach (var (rowId, isExpanded) in level.ExpandedStates)
        {
            _expandedStates[rowId] = isExpanded;
        }

        Update(() =>
        {
            ReplaceChildren(Root, level.Rows, level.TotalCount);
            RestoreExpandedStates(Root);
        });

        Release(previousContent);

        return true;
    }

    /// <summary>
    ///     Removes the rows that the tree had before a search.
    /// </summary>
    public void ClearSuspendedRows()
    {
        if (_suspendedLevel is { } level)
        {
            _suspendedLevel = null;
            SuspendedOffset = 0;
            Release(GetContent(level.Rows));
        }
    }

    /// <summary>
    ///     Marks the content of each row as outdated. A visible row with this mark is pending.
    /// </summary>
    public void Invalidate()
    {
        foreach (var row in LoadedRows.Concat(GetLoadedRows(_suspendedLevel?.Rows ?? [])))
        {
            row.IsOutdated = true;
        }
    }

    /// <summary>
    ///     Adds a row that the control draws.
    /// </summary>
    /// <param name="row">The row.</param>
    public void Show(ExplorerRow row)
    {
        if (!_visibleRows.Contains(row))
        {
            _visibleRows.Add(row);
        }
    }

    /// <summary>
    ///     Removes a row that the control doesn't draw.
    /// </summary>
    /// <param name="row">The row.</param>
    public void Hide(ExplorerRow row)
    {
        _visibleRows.Remove(row);
    }

    /// <summary>
    ///     Finds a visible row whose page isn't loaded.
    /// </summary>
    /// <returns>The row that became visible last, or <see langword="null" /> if each visible row has its content.</returns>
    /// <remarks>The method skips the first level until it has its first rows.</remarks>
    public ExplorerRow? FindPendingRow()
    {
        return _visibleRows.FindLast(row => (!row.IsLoaded || row.IsOutdated) && (row.Parent != Root || Root.TotalCount is not null) && Contains(row));
    }

    /// <summary>
    ///     Finds the pages below the first level that contain the visible rows with outdated content.
    /// </summary>
    /// <returns>The identifier of the row above each page and the index of the first row of the page.</returns>
    public IReadOnlyList<(string ParentId, int Index)> FindOutdatedPages()
    {
        return
        [
            .._visibleRows
                .Where(row => row.IsOutdated && row.Parent != Root && Contains(row))
                .Select(row => (row.Parent!.Content!.RowId, ExplorerReader.GetPageStart(row.Index)))
                .Distinct()
        ];
    }

    /// <summary>
    ///     Determines whether the tree contains a row.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <returns><see langword="true" /> if a level of the tree contains the row; otherwise, <see langword="false" />.</returns>
    public bool Contains(ExplorerRow row)
    {
        while (row.Parent is { } parent)
        {
            if (Array.IndexOf(parent.Children, row) < 0)
            {
                return false;
            }

            row = parent;
        }

        return row == Root;
    }

    /// <summary>
    ///     Finds loaded rows.
    /// </summary>
    /// <param name="rowIds">The identifiers of the rows.</param>
    /// <returns>The rows in the order of the identifiers. The list excludes the rows that the tree doesn't have.</returns>
    public IReadOnlyList<ExplorerRow> FindRows(IReadOnlyCollection<string> rowIds)
    {
        var remainingIds = rowIds.ToHashSet();
        var rows = LoadedRows.Where(row => remainingIds.Remove(row.Content!.RowId)).ToDictionary(row => row.Content!.RowId);

        return [..rowIds.Select(rows.GetValueOrDefault).OfType<ExplorerRow>()];
    }

    /// <summary>
    ///     Selects the rows of a new first level that the tree will expand without loaded children.
    /// </summary>
    /// <param name="roots">The rows of the first level.</param>
    /// <returns>The rows whose children become visible together with the level.</returns>
    public IReadOnlyList<TreeRow> SelectUnloadedBranches(IReadOnlyList<TreeRow> roots)
    {
        var loadedIds = Root.Children.Where(row => row is { IsLoaded: true, TotalCount: not null }).Select(row => row.Content!.RowId).ToHashSet();

        return [..roots.Where(root => root.HasChildren && IsExpanded(root, roots.Count) && !loadedIds.Contains(root.RowId))];
    }

    /// <summary>
    ///     Selects rows in place of the selected ones.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <remarks>The method doesn't raise <see cref="SelectionChanged" />.</remarks>
    public void Select(IEnumerable<ExplorerRow> rows)
    {
        Update(() =>
        {
            Selection.BeginBatchUpdate();
            Selection.Clear();

            foreach (var row in rows)
            {
                Selection.Select(GetPath(row));
            }

            Selection.EndBatchUpdate();
            Selection.RangeAnchorIndex = Selection.SelectedIndex;
        });
    }

    /// <summary>
    ///     Expands a collapsed branch or collapses an expanded one.
    /// </summary>
    /// <param name="row">The branch. The method ignores a row without children.</param>
    public void Toggle(ExplorerRow row)
    {
        if (row.Children.Length == 0)
        {
            return;
        }

        if (IsExpanded(row))
        {
            Source.Collapse(GetPath(row));
        }
        else
        {
            Source.Expand(GetPath(row));
        }
    }

    /// <summary>
    ///     Finds the index of a row among the rows of the expanded branches.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <returns>The index, or <see langword="null" /> if the tree doesn't contain the row or a branch above it is collapsed.</returns>
    public int? FindRowIndex(ExplorerRow row)
    {
        return Contains(row) && Source.Rows.ModelIndexToRowIndex(GetPath(row)) is var rowIndex and >= 0 ? rowIndex : null;
    }

    /// <summary>
    ///     Gets the position of the first selected row.
    /// </summary>
    /// <returns>The rows from the first level to the selected one, or an empty list if no row is selected.</returns>
    public IReadOnlyList<RowPosition> GetSelectedPath()
    {
        var path = new Stack<RowPosition>();

        for (var row = SelectedRows.FirstOrDefault(); row?.Parent is { } parent; row = parent)
        {
            path.Push(new RowPosition(row, Array.IndexOf(parent.Children, row)));
        }

        return [..path];
    }

    /// <summary>
    ///     Finds the row that a person sees at a position after a change of the tree.
    /// </summary>
    /// <param name="path">The rows from the first level to the position.</param>
    /// <returns>
    ///     The last row of the path if the tree contains it; otherwise, the row at the same position of the first changed level or the last row of this level.
    ///     If the level has no rows, the method returns the row above it, or <see langword="null" /> for an empty tree.
    /// </returns>
    public ExplorerRow? FindRow(IReadOnlyList<RowPosition> path)
    {
        var parent = Root;

        foreach (var (row, index) in path)
        {
            if (!parent.Children.Contains(row))
            {
                return parent.Children.Length > 0 ? parent.Children[Math.Min(index, parent.Children.Length - 1)] : parent == Root ? null : parent;
            }

            parent = row;
        }

        return parent;
    }

    /// <summary>
    ///     Expands the branches above rows.
    /// </summary>
    /// <param name="rows">At least one row.</param>
    /// <returns>The index of the first row among the rows of the expanded branches.</returns>
    public int ExpandParents(IReadOnlyList<ExplorerRow> rows)
    {
        foreach (var parent in rows.Select(row => row.Parent!).Where(parent => parent != Root).Distinct())
        {
            Source.Expand(GetPath(parent));
        }

        return Source.Rows.ModelIndexToRowIndex(GetPath(rows[0]));
    }

    /// <summary>
    ///     Expands the rows of a new first level.
    /// </summary>
    /// <param name="roots">The rows of the first level.</param>
    public void Expand(IEnumerable<TreeRow> roots)
    {
        foreach (var root in roots)
        {
            _expandedStates[root.RowId] = true;
        }
    }

    /// <summary>
    ///     Expands or collapses the rows of the documents in a new first level.
    /// </summary>
    /// <param name="roots">The rows of the first level.</param>
    /// <param name="documentExpandedStates">The states from <see cref="DocumentExpandedStates" />. The other rows are unchanged.</param>
    public void SetExpandedStates(IEnumerable<TreeRow> roots, IReadOnlyDictionary<string, bool> documentExpandedStates)
    {
        foreach (var root in roots)
        {
            if (root.DocumentId is { } documentId && documentExpandedStates.TryGetValue(documentId, out var isExpanded))
            {
                _expandedStates[root.RowId] = isExpanded;
            }
        }
    }

    /// <summary>
    ///     Expands the branches that are expanded in another tree.
    /// </summary>
    /// <param name="source">The tree of another window.</param>
    public void CopyExpandedStates(ExplorerTree source)
    {
        foreach (var (rowId, isExpanded) in source._expandedStates)
        {
            _expandedStates[rowId] = isExpanded;
        }
    }

    /// <summary>
    ///     Describes the objects of rows.
    /// </summary>
    /// <param name="rows">The rows of objects.</param>
    /// <param name="objects">The objects that Revit described. A row without a described object shows no object.</param>
    public static void Describe(IReadOnlyList<ExplorerRow> rows, IReadOnlyList<InspectedObject> objects)
    {
        var objectsById = objects.DistinctBy(rowObject => rowObject.ObjectId).ToDictionary(rowObject => rowObject.ObjectId);

        foreach (var row in rows)
        {
            row.Object = objectsById.GetValueOrDefault(row.Content!.ObjectId!);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Release(GetContent(Root.Children));
        ClearSuspendedRows();
        Source.Dispose();
    }

    private void Release(IEnumerable<TreeRow> content)
    {
        _openObjects.Release(content.Select(row => row.ObjectId).OfType<string>());
    }

    private void OnSourceRowExpanded(object? sender, RowEventArgs<HierarchicalRow<ExplorerRow>> eventArgs)
    {
        var row = eventArgs.Row.Model;
        SaveExpandedState(row, isExpanded: true);
        Update(() => RestoreExpandedStates(row));
    }

    private void OnSourceRowCollapsed(object? sender, RowEventArgs<HierarchicalRow<ExplorerRow>> eventArgs)
    {
        SaveExpandedState(eventArgs.Row.Model, isExpanded: false);
    }

    private void OnSelectionChanged(object? sender, TreeSelectionModelSelectionChangedEventArgs<ExplorerRow> eventArgs)
    {
        if (!_isUpdating)
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Changes the rows without <see cref="SelectionChanged" />.
    /// </summary>
    private void Update(Action change)
    {
        var wasUpdating = _isUpdating;
        _isUpdating = true;

        try
        {
            change.Invoke();
        }
        finally
        {
            _isUpdating = wasUpdating;
        }
    }

    /// <summary>
    ///     Finds the rows of a page.
    /// </summary>
    /// <returns>The rows, or <see langword="null" /> if the level contains other rows.</returns>
    private static ExplorerRow[]? FindPageRows(ExplorerRow parent, TreeRows page, int pageSize)
    {
        if (parent.TotalCount != page.TotalCount)
        {
            return null;
        }

        var end = (long)page.Skip + pageSize;
        var pageRows = parent.Children
            .SkipWhile(row => row.Index < page.Skip)
            .TakeWhile(row => row.Index < end)
            .ToArray();

        var hasSameRows = pageRows.Length >= page.Rows.Count && pageRows.Zip(page.Rows).All(pair => pair.First.Content is not { } content || content.RowId == pair.Second.RowId);

        return hasSameRows ? pageRows : null;
    }

    /// <summary>
    ///     Creates the rows of a level. A row with the same identifier preserves its children.
    /// </summary>
    /// <returns>The rows of the page.</returns>
    /// <remarks>The rows of the other pages are outdated. The change of the page moves the rows after it.</remarks>
    private ExplorerRow[] ReplaceLevel(ExplorerRow parent, TreeRows page, int pageSize, bool hasOtherRows)
    {
        var loadedRows = parent.TotalCount is null ? [] : parent.Children.Where(row => row.IsLoaded).ToDictionary(row => row.Content!.RowId);
        var pageRows = page.Rows.Select(row => loadedRows.Remove(row.RowId, out var loadedRow) ? loadedRow : null).ToArray();
        var otherRows = hasOtherRows ? [] : loadedRows.Values.ToDictionary(row => row.Index);
        var shift = page.TotalCount - parent.TotalCount.GetValueOrDefault();
        var children = new ExplorerRow[page.TotalCount];

        for (var index = 0; index < children.Length; index++)
        {
            var row = index < page.Skip ? TakeOutdatedRow(index) : index - page.Skip < pageSize ? pageRows.ElementAtOrDefault(index - page.Skip) : TakeOutdatedRow(index - shift);
            children[index] = row ?? new ExplorerRow(parent, index);
        }

        foreach (var (index, row) in children.Index())
        {
            row.Index = index;
        }

        ReplaceChildren(parent, children, page.TotalCount);

        return [..children.Skip(page.Skip).Take(pageSize)];

        ExplorerRow? TakeOutdatedRow(int previousIndex)
        {
            if (otherRows.Remove(previousIndex, out var row))
            {
                row.IsOutdated = true;
            }

            return row;
        }
    }

    private void ReplaceChildren(ExplorerRow parent, ExplorerRow[] children, int totalCount)
    {
        LevelReplacing?.Invoke(this, EventArgs.Empty);
        parent.ReplaceChildren(children, totalCount);

        if (parent == Root)
        {
            Source.Items = children;
        }
    }

    private void SaveExpandedState(ExplorerRow row, bool isExpanded)
    {
        if (row.Content is { } content)
        {
            _expandedStates[content.RowId] = isExpanded;
        }
    }

    /// <summary>
    ///     Expands the rows of a level whose branches were expanded before.
    /// </summary>
    private void RestoreExpandedStates(ExplorerRow parent)
    {
        if (!HasVisibleChildren(parent))
        {
            return;
        }

        foreach (var row in parent.Children)
        {
            if (row.Content is { HasChildren: true } && IsExpanded(row))
            {
                Source.Expand(GetPath(row));
            }
        }
    }

    // The control clears the selection if a level has other rows, and it preserves a removed row of a collapsed branch
    private void RestoreSelection(IReadOnlyList<ExplorerRow> selectedRows)
    {
        ExplorerRow[] remainingRows = [..selectedRows.Where(Contains)];

        if (!SelectedRows.SequenceEqual(remainingRows))
        {
            Select(remainingRows);
        }
    }

    private bool HasVisibleChildren(ExplorerRow row)
    {
        while (row.Parent is { } parent)
        {
            if (!IsExpanded(row))
            {
                return false;
            }

            row = parent;
        }

        return true;
    }

    private bool IsExpanded(ExplorerRow row)
    {
        return row.Content is { } content && (row.Parent == Root ? IsExpanded(content, Root.Children.Length) : _expandedStates.GetValueOrDefault(content.RowId));
    }

    /// <summary>
    ///     Determines whether a row of the first level is expanded. A single row and the row of the document of the window are expanded until a person collapses them.
    /// </summary>
    private bool IsExpanded(TreeRow root, int rootCount)
    {
        return _expandedStates.GetValueOrDefault(root.RowId, rootCount == 1 || (root.DocumentId is not null && root.DocumentId == ExpandedDocumentId));
    }

    private static IndexPath GetPath(ExplorerRow row)
    {
        var path = new Stack<int>();

        while (row.Parent is { } parent)
        {
            path.Push(Array.IndexOf(parent.Children, row));
            row = parent;
        }

        return new IndexPath(path);
    }

    private static IEnumerable<ExplorerRow> GetLoadedRows(ExplorerRow parent)
    {
        return parent.TotalCount is null ? [] : GetLoadedRows(parent.Children);
    }

    private static IEnumerable<ExplorerRow> GetLoadedRows(IEnumerable<ExplorerRow> rows)
    {
        foreach (var row in rows.Where(row => row.IsLoaded))
        {
            yield return row;

            foreach (var child in GetLoadedRows(row))
            {
                yield return child;
            }
        }
    }

    /// <summary>
    ///     Returns the content of rows and of the rows below them.
    /// </summary>
    private static TreeRow[] GetContent(IEnumerable<ExplorerRow> rows)
    {
        return [..GetLoadedRows(rows).Select(row => row.Content!)];
    }

    /// <summary>
    ///     Represents the first level that a search replaces.
    /// </summary>
    /// <param name="Rows">The rows with the levels below them.</param>
    /// <param name="TotalCount">The number of rows that Revit has in the level.</param>
    /// <param name="ExpandedStates">The identifiers of the branches with their states.</param>
    private sealed record SuspendedLevel(ExplorerRow[] Rows, int TotalCount, IReadOnlyList<KeyValuePair<string, bool>> ExpandedStates);
}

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

using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Sessions;
using TreeDataGridCore;
using TreeDataGridCore.Models;
using TreeDataGridCore.Selection;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Represents the rows of the tree with the expanded branches and the selected rows.
/// </summary>
/// <remarks>
///     <para>The view model loads the pages of a level in any order. <see cref="FindPendingRow" /> names the next page.</para>
///     <para>The tree owns the objects of its rows and releases them together with the content of the rows.</para>
/// </remarks>
internal sealed class ExplorerTree : IDisposable
{
    /// <summary>
    ///     The key of the presentation that draws a row.
    /// </summary>
    public const string RowPresentationKey = "ExplorerRow";

    private readonly Dictionary<string, bool> _expansions = [];
    private readonly OpenObjects _openObjects;
    private readonly List<ExplorerRow> _visibleRows = [];
    private bool _isUpdating;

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
    ///     Gets the source of the control.
    /// </summary>
    public HierarchicalTreeDataGridSource<ExplorerRow> Source { get; }

    /// <summary>
    ///     Gets the invisible row that contains the first level.
    /// </summary>
    public ExplorerRow Root { get; } = new(parent: null, index: 0);

    /// <summary>
    ///     Gets the selected rows in their order.
    /// </summary>
    public IReadOnlyList<ExplorerRow> SelectedRows => [..Selection.SelectedItems.OfType<ExplorerRow>()];

    /// <summary>
    ///     Gets the loaded rows of the expanded and the collapsed branches.
    /// </summary>
    public IEnumerable<ExplorerRow> LoadedRows => GetLoadedRows(Root);

    private ITreeDataGridRowSelectionModel<ExplorerRow> Selection => Source.RowSelection!;

    /// <summary>
    ///     Adds a page of a level.
    /// </summary>
    /// <param name="parent">The row above the level.</param>
    /// <param name="page">The page, or all rows of the first level. The tree becomes the owner of its objects.</param>
    /// <remarks>
    ///     <para>If the number of rows or their identifiers changed, the other pages of the level load again.</para>
    ///     <para>If the page has fewer rows than requested, the tree removes the places without a row.</para>
    /// </remarks>
    public void Apply(ExplorerRow parent, TreeRows page)
    {
        Update(() =>
        {
            var pageSize = Math.Max(ExplorerReader.PageSize, page.Rows.Count);
            var places = FindPlaces(parent, page, pageSize);
            var previousContent = GetContent(places ?? parent.Children);
            places ??= ReplaceLevel(parent, page, pageSize);

            for (var index = 0; index < page.Rows.Count; index++)
            {
                places[index].Load(page.Rows[index]);
            }

            if (page.Rows.Count < places.Length)
            {
                ReplaceChildren(parent, [..parent.Children.Except(places.Skip(page.Rows.Count))], page.TotalCount);
            }

            RestoreExpansions(parent);
            Release(previousContent.Except<TreeRow>(GetContent(places.Take(page.Rows.Count)), ReferenceEqualityComparer.Instance));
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
    ///     Marks the content of each row as outdated. A visible row with this mark is pending.
    /// </summary>
    public void Invalidate()
    {
        foreach (var row in LoadedRows)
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
    ///     Expands the branches above a row.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <returns>The place of the row among the rows of the expanded branches.</returns>
    public int Reveal(ExplorerRow row)
    {
        if (row.Parent is { } parent && parent != Root)
        {
            Source.Expand(GetPath(parent));
        }

        return Source.Rows.ModelIndexToRowIndex(GetPath(row));
    }

    /// <summary>
    ///     Expands the branches that are expanded in another tree.
    /// </summary>
    /// <param name="source">The tree of another window.</param>
    public void CopyExpansions(ExplorerTree source)
    {
        foreach (var (rowId, isExpanded) in source._expansions)
        {
            _expansions[rowId] = isExpanded;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Release(GetContent(Root.Children));
        Source.Dispose();
    }

    private void Release(IEnumerable<TreeRow> content)
    {
        _openObjects.Release(content.Select(row => row.ObjectId).OfType<string>());
    }

    private void OnSourceRowExpanded(object? sender, RowEventArgs<HierarchicalRow<ExplorerRow>> eventArgs)
    {
        var row = eventArgs.Row.Model;
        RememberExpansion(row, isExpanded: true);
        Update(() => RestoreExpansions(row));
    }

    private void OnSourceRowCollapsed(object? sender, RowEventArgs<HierarchicalRow<ExplorerRow>> eventArgs)
    {
        RememberExpansion(eventArgs.Row.Model, isExpanded: false);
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
    ///     Finds the places of a page.
    /// </summary>
    /// <returns>The places, or <see langword="null" /> if the level contains other rows.</returns>
    private static ExplorerRow[]? FindPlaces(ExplorerRow parent, TreeRows page, int pageSize)
    {
        if (parent.TotalCount != page.TotalCount)
        {
            return null;
        }

        var end = (long)page.Skip + pageSize;
        var places = parent.Children
            .SkipWhile(row => row.Index < page.Skip)
            .TakeWhile(row => row.Index < end)
            .ToArray();

        var hasSameRows = places.Length >= page.Rows.Count && places.Zip(page.Rows).All(pair => pair.First.Content is not { } content || content.RowId == pair.Second.RowId);

        return hasSameRows ? places : null;
    }

    /// <summary>
    ///     Creates the places of a level. A row with the same identifier preserves its children.
    /// </summary>
    /// <returns>The places of the page.</returns>
    private ExplorerRow[] ReplaceLevel(ExplorerRow parent, TreeRows page, int pageSize)
    {
        var loadedRows = parent.TotalCount is null ? [] : parent.Children.Where(row => row.IsLoaded).ToDictionary(row => row.Content!.RowId);
        var children = new ExplorerRow[page.TotalCount];

        for (var index = 0; index < children.Length; index++)
        {
            var pageIndex = index - page.Skip;
            var loadedRow = pageIndex >= 0 && pageIndex < page.Rows.Count ? loadedRows.GetValueOrDefault(page.Rows[pageIndex].RowId) : null;
            children[index] = loadedRow ?? new ExplorerRow(parent, index);
            children[index].Index = index;
        }

        ReplaceChildren(parent, children, page.TotalCount);

        return [..children.Skip(page.Skip).Take(pageSize)];
    }

    private void ReplaceChildren(ExplorerRow parent, ExplorerRow[] children, int totalCount)
    {
        parent.ReplaceChildren(children, totalCount);

        if (parent == Root)
        {
            Source.Items = children;
        }
    }

    private void RememberExpansion(ExplorerRow row, bool isExpanded)
    {
        if (row.Content is { } content)
        {
            _expansions[content.RowId] = isExpanded;
        }
    }

    /// <summary>
    ///     Expands the rows of a level whose branches were expanded before.
    /// </summary>
    private void RestoreExpansions(ExplorerRow parent)
    {
        // The source also expands each branch above an expanded row
        if (!HasVisibleChildren(parent))
        {
            return;
        }

        foreach (var row in parent.Children)
        {
            if (row.Content is { ChildCount: > 0 } && IsExpanded(row))
            {
                Source.Expand(GetPath(row));
            }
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

    /// <summary>
    ///     Determines whether a branch is expanded. A single branch of the first level is expanded until a person collapses it.
    /// </summary>
    private bool IsExpanded(ExplorerRow row)
    {
        return row.Content is { } content && _expansions.GetValueOrDefault(content.RowId, row.Parent == Root && Root.Children.Length == 1);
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
}

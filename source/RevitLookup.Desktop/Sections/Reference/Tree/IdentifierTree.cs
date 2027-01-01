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

using RevitLookup.Desktop.Sections.Reference.Identifiers;
using TreeDataGrid.Abstractions;
using TreeDataGrid.Abstractions.Models;
using TreeDataGrid.Abstractions.Selection;

namespace RevitLookup.Desktop.Sections.Reference.Tree;

/// <summary>
///     Represents the rows of the tree with the expanded classes and the selected row.
/// </summary>
internal sealed class IdentifierTree : IDisposable
{
    /// <summary>
    ///     The key of the presentation that draws a row.
    /// </summary>
    public const string RowPresentationKey = "IdentifierNode";

    private bool _isUpdating;

    /// <summary>
    ///     Initializes a new instance of the <see cref="IdentifierTree" /> class.
    /// </summary>
    /// <param name="nodes">The rows of the first level.</param>
    /// <param name="isExpanded"><see langword="true" /> to expand the classes; otherwise, <see langword="false" />.</param>
    public IdentifierTree(IReadOnlyList<IdentifierNode> nodes, bool isExpanded)
    {
        Nodes = nodes;
        Source = new HierarchicalTreeDataGridSource<IdentifierNode>(nodes)
        {
            Columns =
            {
                new HierarchicalExpanderColumn<IdentifierNode>(new TemplateColumn<IdentifierNode>(header: null, RowPresentationKey, GridLength.Star), static node => node.Children)
            }
        };

        Selection.SingleSelect = true;
        Selection.SelectionChanged += OnSelectionChanged;

        if (isExpanded)
        {
            Source.ExpandAll();
        }
    }

    /// <summary>
    ///     An event that is raised when a person selects another row.
    /// </summary>
    public event EventHandler<NodeSelectedEventArgs>? NodeSelected;

    /// <summary>
    ///     Gets the rows of the first level.
    /// </summary>
    public IReadOnlyList<IdentifierNode> Nodes { get; }

    /// <summary>
    ///     Gets the source of the control.
    /// </summary>
    public HierarchicalTreeDataGridSource<IdentifierNode> Source { get; }

    /// <summary>
    ///     Gets the selected row, or <see langword="null" />.
    /// </summary>
    public IdentifierNode? SelectedNode => Selection.SelectedItem;

    private ITreeDataGridRowSelectionModel<IdentifierNode> Selection => Source.RowSelection!;

    /// <summary>
    ///     Finds a row of the first level.
    /// </summary>
    /// <param name="name">The name of the row.</param>
    /// <returns>The row, or <see langword="null" /> if the tree has none.</returns>
    public IdentifierNode? FindBranch(string name)
    {
        return Nodes.FirstOrDefault(node => node.Name == name);
    }

    /// <summary>
    ///     Finds the row of an identifier.
    /// </summary>
    /// <param name="identifier">The identifier.</param>
    /// <returns>The row, or <see langword="null" /> if the tree has none.</returns>
    public IdentifierNode? Find(IdentifierRow identifier)
    {
        return FindBranch(identifier.ClassName)?.Children.FirstOrDefault(child => child.Identifier == identifier);
    }

    /// <summary>
    ///     Selects a row without <see cref="NodeSelected" />.
    /// </summary>
    /// <param name="node">The row, or <see langword="null" /> to select none.</param>
    public void Select(IdentifierNode? node)
    {
        _isUpdating = true;

        if (node is null)
        {
            Selection.Clear();
        }
        else
        {
            Selection.SelectedIndex = GetPath(node);
        }

        _isUpdating = false;
    }

    /// <summary>
    ///     Expands a collapsed class or collapses an expanded one.
    /// </summary>
    /// <param name="node">The class. The method ignores a row without children.</param>
    public void Toggle(IdentifierNode node)
    {
        if (node.Children.Count == 0)
        {
            return;
        }

        var path = GetPath(node);

        if (IsExpanded(path))
        {
            Source.Collapse(path);
        }
        else
        {
            Source.Expand(path);
        }
    }

    /// <summary>
    ///     Finds the index of a row among the rows of the expanded classes.
    /// </summary>
    /// <param name="node">The row.</param>
    /// <returns>The index, or <see langword="null" /> if the class above the row is collapsed.</returns>
    public int? FindRowIndex(IdentifierNode node)
    {
        return Source.Rows.ModelIndexToRowIndex(GetPath(node)) is var rowIndex and >= 0 ? rowIndex : null;
    }

    /// <summary>
    ///     Expands the class above a row.
    /// </summary>
    /// <param name="node">The row.</param>
    /// <returns>The index of the row among the rows of the expanded classes.</returns>
    public int ExpandParents(IdentifierNode node)
    {
        if (node.Parent is { } parent)
        {
            Source.Expand(GetPath(parent));
        }

        return Source.Rows.ModelIndexToRowIndex(GetPath(node));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Selection.SelectionChanged -= OnSelectionChanged;
        Source.Dispose();
    }

    private bool IsExpanded(IndexPath path)
    {
        return Source.Rows[Source.Rows.ModelIndexToRowIndex(path)] is HierarchicalRow<IdentifierNode> { IsExpanded: true };
    }

    private void OnSelectionChanged(object? sender, TreeSelectionModelSelectionChangedEventArgs<IdentifierNode> eventArgs)
    {
        if (!_isUpdating && SelectedNode is { } node)
        {
            NodeSelected?.Invoke(this, new NodeSelectedEventArgs(node));
        }
    }

    private IndexPath GetPath(IdentifierNode node)
    {
        return node.Parent is { } parent ? new IndexPath(IndexOf(Nodes, parent), IndexOf(parent.Children, node)) : new IndexPath(IndexOf(Nodes, node));
    }

    private static int IndexOf(IReadOnlyList<IdentifierNode> nodes, IdentifierNode node)
    {
        return ((IList<IdentifierNode>)nodes).IndexOf(node);
    }
}

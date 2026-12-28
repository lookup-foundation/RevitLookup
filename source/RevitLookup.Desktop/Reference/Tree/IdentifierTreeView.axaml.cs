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

using Avalonia.Controls;
using Avalonia.Controls.Models.TreeDataGrid;
using Avalonia.Controls.Presentation;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using RevitLookup.Desktop.Explorer;

namespace RevitLookup.Desktop.Reference.Tree;

/// <summary>
///     Represents the island with the tree of the classes.
/// </summary>
internal sealed partial class IdentifierTreeView : UserControl, ITreeView
{
    private IdentifierTreeViewModel? _viewModel;

    /// <summary>
    ///     Initializes a new instance of the <see cref="IdentifierTreeView" /> class.
    /// </summary>
    public IdentifierTreeView()
    {
        InitializeComponent();
        Tree.PresentationOptions = CreatePresentation();
    }

    /// <inheritdoc />
    public void FocusRow()
    {
        var row = _viewModel?.Tree.SelectedNode is { } node ? _viewModel.Tree.Reveal(node) : 0;

        Tree.RowsPresenter?.BringIntoView(row);
        Tree.TryGetCell(columnIndex: 0, row)?.Focus(NavigationMethod.Directional);
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);

        _viewModel?.RowRevealed -= OnViewModelRowRevealed;
        _viewModel = DataContext as IdentifierTreeViewModel;
        _viewModel?.RowRevealed += OnViewModelRowRevealed;
    }

    private static TreeDataGridPresentationOptions<IdentifierNode> CreatePresentation()
    {
        return new TreeDataGridPresentationOptions<IdentifierNode>
        {
            Columns =
            {
                [IdentifierTree.RowPresentationKey] = static column => new TemplateColumn<IdentifierNode>(column.Header, IdentifierTree.RowPresentationKey)
            }
        };
    }

    // The next layout adds the rows of a class that the view model expanded for this row
    private void OnViewModelRowRevealed(object? sender, int row)
    {
        Dispatcher.UIThread.Post(() => Tree.RowsPresenter?.BringIntoView(row), DispatcherPriority.Loaded);
    }

    private void OnTreeDoubleTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (eventArgs.Source is Control source && source.FindAncestorOfType<ToggleButton>(includeSelf: true) is null && Tree.TryGetRowModel<IdentifierNode>(source, out var node))
        {
            _viewModel!.Tree.Toggle(node);
        }
    }

    private void OnTreeTextInput(object? sender, TextInputEventArgs eventArgs)
    {
        if (!string.IsNullOrWhiteSpace(eventArgs.Text))
        {
            eventArgs.Handled = true;
            _viewModel!.SearchText = eventArgs.Text;
            _viewModel.IsSearchOpen = true;
        }
    }
}

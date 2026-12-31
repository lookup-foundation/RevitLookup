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

using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Models.TreeDataGrid;
using Avalonia.Controls.Presentation;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Menus;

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

    /// <summary>
    ///     Gets or sets the command that opens a new window with the same content.
    /// </summary>
    [GeneratedStyledProperty]
    public partial ICommand? OpenNewWindowCommand { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the parents of the first visible row remain at the top.
    /// </summary>
    [GeneratedStyledProperty(DefaultValue = true)]
    public partial bool HasStickyLines { get; set; }

    /// <summary>
    ///     Gets or sets the maximum number of parents at the top. 0 shows every parent.
    /// </summary>
    [GeneratedStyledProperty]
    public partial int MaxStickyLineCount { get; set; }

    /// <inheritdoc />
    public void FocusRow()
    {
        var row = _viewModel?.Tree.SelectedNode is { } node ? _viewModel.Tree.Reveal(node) : 0;

        Tree.RowsPresenter?.BringIntoView(row);
        Tree.TryGetCell(columnIndex: 0, row)?.Focus(NavigationMethod.Directional);
    }

    /// <inheritdoc />
    public void FocusTree()
    {
        Tree.FocusRow(_viewModel?.Tree is { SelectedNode: { } node } tree ? tree.FindPlace(node) : null);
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

    private async void OnTreeContextRequested(object? sender, ContextRequestedEventArgs eventArgs)
    {
        if (eventArgs.Source is Control source && (source == Tree || Tree.TryGetRowModel<IdentifierNode>(source, out _)) && _viewModel?.Tree.SelectedNode is { } node)
        {
            eventArgs.Handled = true;
            await CommandMenu.ShowAsync(Tree, eventArgs, CommandMenu.NoObjects, _ => CreateMenuGroups(node));
        }
    }

    private IEnumerable<IReadOnlyList<Control>> CreateMenuGroups(IdentifierNode node)
    {
        return
        [
            [CommandMenu.CreateItem("Open in New Window", new KeyGesture(Key.Enter, KeyModifiers.Shift), () => OpenNewWindowCommand?.Execute(null), Symbol.WindowNew)],
            node.Identifier is { } identifier ? IdentifierMenu.CreateCopyItems([identifier], Copy) : [CommandMenu.CreateItem("Copy Name", new KeyGesture(Key.C, KeyModifiers.Control), () => Copy(node.Name))],
            CommandMenu.CreateDocumentationItems(_viewModel!.FindDocumentation(), this.OpenPage)
        ];
    }

    private void OnTreeKeyDown(object? sender, KeyEventArgs eventArgs)
    {
        if (eventArgs is { Key: Key.C, KeyModifiers: KeyModifiers.Control } && _viewModel?.Tree.SelectedNode is { } node)
        {
            eventArgs.Handled = true;
            Copy(node.Name);
        }
    }

    // The application logs an exception of the clipboard
    private async void Copy(string text)
    {
        await this.CopyAsync(text);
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

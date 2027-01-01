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
using Avalonia.Controls.Primitives;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Objects.Menus;
using RevitLookup.Desktop.Trees;
using TreeDataGrid.Controls.A;
using TreeDataGrid.Controls.A.Models.TreeDataGrid;
using TreeDataGrid.Controls.A.Presentation;
using TreeDataGrid.Controls.A.Primitives;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Represents the island with the tree.
/// </summary>
internal sealed partial class ExplorerView : UserControl, ITreeView
{
    /// <summary>
    ///     The rows of the tree by their controls. A row at the top of the tree and the same row in its own place have different controls.
    /// </summary>
    private readonly Dictionary<TreeDataGridRow, ExplorerRow> _rows = [];

    private FocusedRow? _focusedRow;
    private ExplorerViewModel? _viewModel;
    private TopLevel? _window;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ExplorerView" /> class.
    /// </summary>
    public ExplorerView()
    {
        InitializeComponent();
        Tree.PresentationOptions = CreatePresentation();
    }

    /// <summary>
    ///     Gets the converter from the kind of an active pick to the text for the person.
    /// </summary>
    public static IValueConverter ToPickPrompt { get; } = new FuncValueConverter<PickKind?, string?>(pickKind => pickKind switch
    {
        PickKind.Face => "Pick a face in Revit",
        PickKind.Edge => "Pick an edge in Revit",
        PickKind.Point => "Pick a point in Revit",
        PickKind.SubElement => "Pick a subelement in Revit",
        PickKind.LinkedElement => "Pick a linked element in Revit",
        _ => null
    });

    /// <summary>
    ///     Gets or sets the command that shows the selected objects in a new window.
    /// </summary>
    [GeneratedStyledProperty]
    public partial ICommand? OpenNewWindowCommand { get; set; }

    /// <inheritdoc />
    public void FocusRow()
    {
        var row = _viewModel?.Tree.SelectedRows is [var selectedRow, ..] ? _viewModel.Tree.ExpandParents([selectedRow]) : 0;

        Tree.RowsPresenter?.BringIntoView(row);
        Tree.TryGetCell(columnIndex: 0, row)?.Focus(NavigationMethod.Directional);
    }

    /// <inheritdoc />
    public void FocusTree()
    {
        Tree.FocusRow(FindSelectedRowIndex());
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);

        _viewModel?.RowSelection.BringIntoViewRequested -= OnRowSelectionBringIntoViewRequested;
        _viewModel?.Loader.SearchShown -= OnLoaderSearchShown;
        _viewModel?.Tree.LevelReplacing -= OnTreeLevelReplacing;
        _viewModel = DataContext as ExplorerViewModel;
        _viewModel?.RowSelection.BringIntoViewRequested += OnRowSelectionBringIntoViewRequested;
        _viewModel?.Loader.SearchShown += OnLoaderSearchShown;
        _viewModel?.Tree.LevelReplacing += OnTreeLevelReplacing;
        UpdateIsWindowVisible();
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs eventArgs)
    {
        base.OnAttachedToVisualTree(eventArgs);

        _window = TopLevel.GetTopLevel(this);
        _window?.PropertyChanged += OnWindowPropertyChanged;
        UpdateIsWindowVisible();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs eventArgs)
    {
        base.OnDetachedFromVisualTree(eventArgs);

        _window?.PropertyChanged -= OnWindowPropertyChanged;
        _window = null;
        UpdateIsWindowVisible();
    }

    private void OnWindowPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.Property == IsVisibleProperty)
        {
            UpdateIsWindowVisible();
        }
    }

    private void UpdateIsWindowVisible()
    {
        _viewModel?.IsWindowVisible = _window is { IsVisible: true };
    }

    private static TreeDataGridPresentationOptions<ExplorerRow> CreatePresentation()
    {
        return new TreeDataGridPresentationOptions<ExplorerRow>
        {
            Columns =
            {
                [ExplorerTree.RowPresentationKey] = column => new TemplateColumn<ExplorerRow>(column.Header, ExplorerTree.RowPresentationKey)
            }
        };
    }

    private void OnRowSelectionBringIntoViewRequested(object? sender, BringIntoViewRequestedEventArgs eventArgs)
    {
        Dispatcher.UIThread.Post(() => Tree.RowsPresenter?.BringIntoView(eventArgs.RowIndex), DispatcherPriority.Loaded);
    }

    private void OnLoaderSearchShown(object? sender, SearchShownEventArgs eventArgs)
    {
        if (Tree.Scroll is not ScrollViewer scrollViewer)
        {
            return;
        }

        var tree = _viewModel!.Tree;
        tree.SuspendedOffset ??= scrollViewer.Offset.Y;
        scrollViewer.Offset = default;

        if (eventArgs.IsResult)
        {
            return;
        }

        Tree.UpdateLayout();
        scrollViewer.Offset = new Vector(0, tree.SuspendedOffset.Value);
        tree.SuspendedOffset = null;

        if (_window?.FocusManager.GetFocusedElement() is null)
        {
            FocusTree();
        }
    }

    private void OnTreeLevelReplacing(object? sender, EventArgs eventArgs)
    {
        if (_focusedRow is null && Tree.IsKeyboardFocusWithin && _window?.FocusManager.GetFocusedElement() is Control element && Tree.TryGetRow(element, out var row) && row.Model is ExplorerRow model)
        {
            _focusedRow = new FocusedRow(model, row.RowIndex);
            Dispatcher.UIThread.Post(RestoreFocus, DispatcherPriority.Loaded);
        }
    }

    private void RestoreFocus()
    {
        var focusedRow = _focusedRow!;
        _focusedRow = null;

        if (_viewModel is { } viewModel && (Tree.IsKeyboardFocusWithin || _window?.FocusManager.GetFocusedElement() is null))
        {
            Tree.FocusRow(viewModel.Tree.FindRowIndex(focusedRow.Row) ?? FindSelectedRowIndex() ?? Math.Min(focusedRow.RowIndex, viewModel.Tree.Source.Rows.Count - 1));
        }
    }

    private int? FindSelectedRowIndex()
    {
        return _viewModel?.Tree is { SelectedRows: [var selectedRow, ..] } tree ? tree.FindRowIndex(selectedRow) : null;
    }

    private void OnTreeRowPrepared(object? sender, TreeDataGridRowEventArgs eventArgs)
    {
        if (eventArgs.Row.Model is ExplorerRow row)
        {
            _rows[eventArgs.Row] = row;
            _viewModel!.ShowRow(row);
        }
    }

    private void OnTreeRowClearing(object? sender, TreeDataGridRowEventArgs eventArgs)
    {
        if (_rows.Remove(eventArgs.Row, out var row) && !_rows.ContainsValue(row))
        {
            _viewModel!.HideRow(row);
        }
    }

    private void OnTreeTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (eventArgs.Source is Control source && source.FindAncestorOfType<ToggleButton>(includeSelf: true) is null && source.FindAncestorOfType<TreeDataGridRow>(includeSelf: true) is not null && _viewModel!.Tree.SelectedRows is [var row])
        {
            _viewModel.Navigator.OpenOwner(row);
        }
    }

    private void OnTreeDoubleTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (eventArgs.Source is Control source && source.FindAncestorOfType<ToggleButton>(includeSelf: true) is null && Tree.TryGetRowModel<ExplorerRow>(source, out var row))
        {
            _viewModel!.Tree.Toggle(row);
        }
    }

    private void OnTreeKeyDown(object? sender, KeyEventArgs eventArgs)
    {
        eventArgs.Handled = SelectionShortcuts.TryExecute(this, _viewModel!, eventArgs);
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

    private async void OnTreeContextRequested(object? sender, ContextRequestedEventArgs eventArgs)
    {
        if (_viewModel is not { Tree.SelectedRows.Count: > 0 } viewModel || eventArgs.Source is not Control source || source != Tree && !Tree.TryGetRowModel<ExplorerRow>(source, out _))
        {
            return;
        }

        eventArgs.Handled = true;
        await CommandMenu.ShowAsync(Tree, eventArgs, viewModel.DescribeSelectionAsync(), CreateMenuGroups);
    }

    private IEnumerable<IReadOnlyList<Control>> CreateMenuGroups(IReadOnlyList<InspectedObject> objects)
    {
        var viewModel = _viewModel!;

        return
        [
            [CommandMenu.CreateItem(MenuCommand.OpenInNewWindow, () => OpenNewWindowCommand?.Execute(null))],
            CommandMenu.CreateObjectItems(objects, viewModel),
            CommandMenu.CreateCopyItems(viewModel.GetCopyFormats(), format => this.Copy(viewModel, format)),
            CommandMenu.CreateDocumentationItems(viewModel.FindDocumentation(), this.OpenPage)
        ];
    }

    /// <summary>
    ///     Represents the row with the keyboard focus and its index among the visible rows before a change of the tree.
    /// </summary>
    private sealed record FocusedRow(ExplorerRow Row, int RowIndex);
}

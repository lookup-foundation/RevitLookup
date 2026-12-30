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
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.DataGridSorting;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Icons;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Menus;

namespace RevitLookup.Desktop.Inspector.Comparison.Table;

/// <summary>
///     Represents the table of a <see cref="ComparisonStep" />: a row is an object, and a column is a member.
/// </summary>
internal sealed partial class ObjectTableView : UserControl
{
    private const double TableRowHeight = 36;

    private readonly MemberColumns _columns;
    private readonly HashSet<DataGridRow> _loadedRows = [];
    private readonly ObjectRows _rows = new();
    private bool _isNewWindowClick;
    private bool _isUpdating;

    /// <summary>
    ///     The scroll position after the first layout of the rows, or <see langword="null" /> if the table already has it.
    /// </summary>
    private double? _nextOffset;

    private ComparisonStep? _step;
    private Range? _visibleRange;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ObjectTableView" /> class.
    /// </summary>
    public ObjectTableView()
    {
        InitializeComponent();
        DataTemplates.AddRange(new ContentTemplates());

        // The step sorts the numbers by their values, and the table only shows the order
        _columns = new MemberColumns(Objects, _rows);
        _columns.NameColumn.CustomSortComparer = System.Collections.Comparer.Default;
        Objects.ItemsSource = _rows;
        Objects.SortingAdapterFactory = new StepSortingAdapter.Factory();
        Objects.SortingModel.MultiSort = false;
        Objects.SortingModel.SortingChanged += OnSortingChanged;
        Objects.LayoutUpdated += OnObjectsLayoutUpdated;

        AddHandler(PointerReleasedEvent, OnPointerReleasedPreview, RoutingStrategies.Tunnel);
        AddHandler(Button.ClickEvent, OnButtonClick, RoutingStrategies.Bubble);
        AddHandler(DoubleTappedEvent, OnRowDoubleTapped, RoutingStrategies.Bubble);
        AddHandler(KeyDownEvent, OnKeyDownPreview, RoutingStrategies.Tunnel);
    }

    /// <summary>
    ///     Gets or sets the open object, whose commands act on the selected rows.
    /// </summary>
    [GeneratedStyledProperty]
    public partial InspectorViewModel? Inspector { get; set; }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);

        if (_step is not null)
        {
            _step.Table.ScrollOffset = _nextOffset ?? Objects.VerticalOffset;
            _step.PropertyChanged -= OnStepPropertyChanged;
            _step.Table.PropertyChanged -= OnTablePropertyChanged;
            _step.RowRequested -= OnStepRowRequested;
        }

        _step = DataContext as ComparisonStep;
        this.ShowBars(_step, PendingRows);
        if (_step is null)
        {
            _rows.Show([]);
            return;
        }

        _step.PropertyChanged += OnStepPropertyChanged;
        _step.Table.PropertyChanged += OnTablePropertyChanged;
        _step.RowRequested += OnStepRowRequested;
        ShowOrder();
        ShowColumns();
        ShowRows();
        _nextOffset = _step.Table.ScrollOffset;
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property != BoundsProperty)
        {
            return;
        }

        var rowCount = (int)Math.Ceiling(Bounds.Height / TableRowHeight);
        if (PendingRows.ItemCount != rowCount)
        {
            PendingRows.ItemsSource = Enumerable.Range(0, rowCount).ToArray();
        }
    }

    private void ShowRows()
    {
        var hasFocus = Objects.IsKeyboardFocusWithin;

        _isUpdating = true;
        _rows.Show(_step!.Objects);
        ShowSelection();
        _isUpdating = false;
        _visibleRange = null;
        _columns.UpdateNameWidth(_step.Objects);

        // The focused row can be absent from the new rows
        if (hasFocus)
        {
            Objects.Focus();
        }
    }

    private void ShowSelection()
    {
        if (_step!.SelectedRow is not ItemRow row || !_step.Objects.Contains(row))
        {
            Objects.SelectedItems.Clear();
            return;
        }

        Objects.SelectedItem = row;

        foreach (var otherRow in _step.SelectedRows.Where(selectedRow => selectedRow != _step.SelectedRow))
        {
            Objects.SelectedItems.Add(otherRow);
        }
    }

    private bool ShowColumns()
    {
        var hasNewRows = _columns.Show(_step!);
        UpdateCells();

        return hasNewRows;
    }

    private void UpdateCells()
    {
        foreach (var cell in _loadedRows.SelectMany(row => row.GetVisualDescendants().OfType<ComparedCell>()))
        {
            cell.Update();
        }
    }

    private void ShowOrder()
    {
        _isUpdating = true;

        if (_step!.Table.Order is { } order)
        {
            Objects.SortingModel.Apply([new SortingDescriptor(order.Member is null ? _columns.NameColumn.ColumnKey : order.Member, order.IsDescending ? ListSortDirection.Descending : ListSortDirection.Ascending, comparer: System.Collections.Comparer.Default)]);
        }
        else
        {
            Objects.SortingModel.Clear();
        }

        _isUpdating = false;
    }

    private void OnSortingChanged(object? sender, SortingChangedEventArgs eventArgs)
    {
        if (!_isUpdating)
        {
            _step?.Table.Sort(eventArgs.NewDescriptors is [var descriptor, ..] ? new RowOrder(descriptor.ColumnId as MemberKey, descriptor.Direction is ListSortDirection.Descending) : null);
        }
    }

    private void OnStepPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(ComparisonStep.Rows):
                ShowRows();
                break;
            case nameof(ComparisonStep.IsPending):
                this.ShowBars(_step, PendingRows);
                break;
            case nameof(ComparisonStep.Comparison):
                UpdateCells();
                _columns.UpdateNameWidth(_step!.Objects);
                break;
            case nameof(ComparisonStep.SelectedRow) when !_isUpdating:
                _isUpdating = true;
                ShowSelection();
                _isUpdating = false;
                break;
        }
    }

    private void OnTablePropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(ObjectTable.Columns):
                var offset = _nextOffset ?? Objects.VerticalOffset;
                if (ShowColumns())
                {
                    ShowRows();
                    _nextOffset = offset;
                }

                break;
            case nameof(ObjectTable.EditedRow):
                UpdateCells();
                break;
        }
    }

    private void OnStepRowRequested(object? sender, InspectorRow row)
    {
        Objects.ScrollIntoView(row, column: null);
    }

    private void OnObjectsLoadingRow(object? sender, DataGridRowEventArgs eventArgs)
    {
        _loadedRows.Add(eventArgs.Row);
        _visibleRange = null;
    }

    private void OnObjectsUnloadingRow(object? sender, DataGridRowEventArgs eventArgs)
    {
        _loadedRows.Remove(eventArgs.Row);
        _visibleRange = null;
    }

    private void OnObjectsLayoutUpdated(object? sender, EventArgs eventArgs)
    {
        if (_step is null || _loadedRows.Count == 0)
        {
            return;
        }

        if (_nextOffset is { } offset)
        {
            _nextOffset = null;
            Objects.ScrollByVerticalOffset(offset - Objects.VerticalOffset);
        }

        if (_visibleRange is not null)
        {
            return;
        }

        var indexes = _loadedRows.Select(row => row.Index).Where(index => index >= 0).DefaultIfEmpty().ToArray();
        _visibleRange = indexes.Min()..(indexes.Max() + 1);
        _step.SetVisibleRange(_visibleRange.Value);
    }

    private void OnObjectsSelectionChanged(object? sender, SelectionChangedEventArgs eventArgs)
    {
        if (_isUpdating || _columns.IsUpdating || _step is null)
        {
            return;
        }

        _isUpdating = true;
        _step.Select([..Objects.SelectedItems.OfType<InspectorRow>()], Objects.SelectedItem as InspectorRow);
        _isUpdating = false;
    }

    private void OnObjectsColumnReordered(object? sender, DataGridColumnEventArgs eventArgs)
    {
        if (_columns.IsUpdating || Inspector is null || eventArgs.Column is not MemberColumn column)
        {
            return;
        }

        Inspector.Comparison.MoveColumn(column.Member.Values.Key, _columns.FindPrevious(column)?.Member.Values.Key);
    }

    // The click of a button has no modifiers, and the release of the pointer before it has them
    private void OnPointerReleasedPreview(object? sender, PointerReleasedEventArgs eventArgs)
    {
        _isNewWindowClick = eventArgs.KeyModifiers is KeyModifiers.Control;
    }

    private void OnButtonClick(object? sender, RoutedEventArgs eventArgs)
    {
        if (_isNewWindowClick && eventArgs.Source is Button { Command: not null } button && FindRow(button) is { } row)
        {
            Open(row, button.DataContext is LinkValue ? button.FindAncestorOfType<ComparedCell>() : null, isNewWindow: true);
            eventArgs.Handled = true;
        }

        _isNewWindowClick = false;
    }

    private void OnRowDoubleTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (eventArgs.Source is not Visual source || ValueEditorView.Contains(source) || source.FindAncestorOfType<Button>(includeSelf: true) is not null || FindRow(source) is not { } row)
        {
            return;
        }

        var cell = FindCell(source);
        if (cell?.Value is { CanOpen: true } || !Edit(cell))
        {
            Open(row, cell, isNewWindow: false);
        }

        eventArgs.Handled = true;
    }

    private bool Edit(ComparedCell? cell)
    {
        if (cell?.Value is not { Member.HasEditedText: true })
        {
            return false;
        }

        Inspector?.EditValueCommand.Execute(cell.Member);

        return true;
    }

    private async void OnObjectsContextRequested(object? sender, ContextRequestedEventArgs eventArgs)
    {
        if (Inspector is not { } inspector || _step is not { State: not StepState.Replaced } step || eventArgs.Source is not Visual source)
        {
            return;
        }

        if (source.FindAncestorOfType<DataGridColumnHeader>(includeSelf: true) is { Content: ComparedRow header })
        {
            eventArgs.Handled = true;
            await CommandMenu.ShowAsync(Objects, eventArgs, CommandMenu.NoObjects, _ => ColumnMenu.CreateGroups(header, inspector.Comparison));
            return;
        }

        var row = FindRow(source) ?? step.SelectedRow as ItemRow;
        if (row is null)
        {
            return;
        }

        eventArgs.Handled = true;
        step.Select(step.SelectedRows.Contains(row) ? step.SelectedRows : [row], row);

        var cell = FindCell(source) ?? FindCurrentCell();
        step.Table.CurrentMember = cell?.Member;
        var menu = new RowMenu(inspector, step, format => Copy(format), this.OpenPage) { Cell = cell is null ? null : new ValueCell(cell.Member, cell.Value) };
        await CommandMenu.ShowAsync(Objects, eventArgs, inspector.DescribeSelectionAsync(), menu.CreateGroups);
    }

    // The application logs an exception of the clipboard
    private async void Copy(CopyFormat? format)
    {
        await this.CopyAsync(await Inspector!.CreateCopyTextAsync(format));
    }

    private void OnKeyDownPreview(object? sender, KeyEventArgs eventArgs)
    {
        if (_step is not { State: not StepState.Replaced } step || step.SelectedRow is not ItemRow row || ValueEditorView.Contains(eventArgs.Source))
        {
            return;
        }

        switch (eventArgs.KeyModifiers, eventArgs.Key)
        {
            case (KeyModifiers.None, Key.Enter):
                Open(row, FindCurrentCell(), isNewWindow: false);
                break;
            case (KeyModifiers.Shift, Key.Enter):
                Open(row, FindCurrentCell(), isNewWindow: true);
                break;
            case (KeyModifiers.Control, Key.C):
                step.Table.CurrentMember = FindCurrentCell()?.Member;
                Copy(format: null);
                break;
            case (KeyModifiers.None, Key.F2):
                Edit(FindCurrentCell());
                break;
            case (KeyModifiers.None, Key.F6):
                Inspector?.SelectInRevitCommand.Execute(null);
                break;
            case (KeyModifiers.None, Key.F7):
                Inspector?.ShowInRevitCommand.Execute(null);
                break;
            case (KeyModifiers.None, Key.Delete):
                Inspector?.DeleteCommand.Execute(null);
                break;
            default:
                return;
        }

        eventArgs.Handled = true;
    }

    private void Open(ItemRow row, ComparedCell? cell, bool isNewWindow)
    {
        if (cell?.Value is { CanOpen: true })
        {
            _step!.OpenValue(row, cell.Member, isNewWindow);
        }
        else if (isNewWindow)
        {
            row.OpenInNewWindow();
        }
        else
        {
            row.OpenCommand.Execute(null);
        }
    }

    private static ItemRow? FindRow(Visual source)
    {
        return source.FindAncestorOfType<DataGridRow>(includeSelf: true)?.DataContext as ItemRow;
    }

    private static ComparedCell? FindCell(Visual source)
    {
        return source.FindAncestorOfType<DataGridCell>(includeSelf: true)?.FindDescendantOfType<ComparedCell>();
    }

    private ComparedCell? FindCurrentCell()
    {
        return _loadedRows.FirstOrDefault(row => row.DataContext == Objects.SelectedItem)?.GetVisualDescendants().OfType<ComparedCell>().FirstOrDefault(cell => cell.Member == (Objects.CurrentColumn as MemberColumn)?.Member);
    }
}

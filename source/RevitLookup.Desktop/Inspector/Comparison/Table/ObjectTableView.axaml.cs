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
    /// <summary>
    ///     The smallest width of a column.
    /// </summary>
    private const double MinColumnWidth = 96;

    /// <summary>
    ///     The largest width of a column that its values set.
    /// </summary>
    private const double MaxColumnWidth = 300;

    /// <summary>
    ///     The width of the padding and of the place for the sorting icon in the header of the theme.
    /// </summary>
    private const double HeaderPadding = 44;

    /// <summary>
    ///     The width of the margin of a cell and of the padding of a value with a background.
    /// </summary>
    private const double CellPadding = 32;

    private const double TableRowHeight = 36;

    /// <summary>
    ///     The number of the texts whose width determines the width of a column.
    /// </summary>
    private const int MeasuredTextCount = 4;

    private static readonly FuncDataTemplate<ComparedRow> HeaderTemplate = new((_, _) => new ColumnHeaderView());

    private readonly Dictionary<MemberKey, MemberColumn> _columns = [];
    private readonly HashSet<DataGridRow> _loadedRows = [];

    /// <summary>
    ///     The widths that a person set for the columns that the table doesn't show.
    /// </summary>
    private readonly Dictionary<MemberKey, DataGridLength> _resizedWidths = [];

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
        NameColumn.CustomSortComparer = System.Collections.Comparer.Default;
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

    private DataGridColumn NameColumn => Objects.Columns[0];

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
            _step.TableOffset = _nextOffset ?? Objects.VerticalOffset;
            _step.PropertyChanged -= OnStepPropertyChanged;
            _step.RowRequested -= OnStepRowRequested;
        }

        _step = DataContext as ComparisonStep;
        if (_step is null)
        {
            _rows.Show([]);
            return;
        }

        _step.PropertyChanged += OnStepPropertyChanged;
        _step.RowRequested += OnStepRowRequested;
        ShowOrder();
        ShowColumns();
        ShowRows();
        _nextOffset = _step.TableOffset;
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
        UpdateNameWidth();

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

    private void ShowColumns()
    {
        var members = _step!.Columns;
        var keys = members.Select(member => member.Values.Key).ToHashSet();

        _isUpdating = true;
        foreach (var (key, column) in _columns.Where(column => !keys.Contains(column.Key)).ToArray())
        {
            if (column.IsResized)
            {
                _resizedWidths[key] = column.Width;
            }

            Objects.Columns.Remove(column);
            _columns.Remove(key);
        }

        foreach (var (index, member) in members.Index())
        {
            if (_columns.TryGetValue(member.Values.Key, out var column))
            {
                column.Show(_step, member);
            }
            else
            {
                column = CreateColumn(member);
                _columns[member.Values.Key] = column;
                Objects.Columns.Add(column);
            }

            // The first column contains the names of the objects
            if (column.DisplayIndex != index + 1)
            {
                column.DisplayIndex = index + 1;
            }
        }

        _isUpdating = false;
        UpdateCells();
    }

    private MemberColumn CreateColumn(ComparedRow member)
    {
        var longestTexts = member.Values.Shares.OrderByDescending(share => share.Text?.Length).Take(MeasuredTextCount).Select(member.Distribution.FormatShare);
        var column = new MemberColumn(_step!, member, GetWidth(member.Name, longestTexts)) { HeaderTemplate = HeaderTemplate };

        if (_resizedWidths.TryGetValue(member.Values.Key, out var width))
        {
            column.Width = width;
        }

        return column;
    }

    private void UpdateCells()
    {
        foreach (var cell in _loadedRows.SelectMany(row => row.GetVisualDescendants().OfType<ComparedCell>()))
        {
            cell.Update();
        }
    }

    private void UpdateNameWidth()
    {
        // The table has the same names after a sorting and a search
        var longestRows = _step!.Objects.OrderByDescending(row => row.Name.Length + (row.Content?.Description?.Length ?? 0)).Take(MeasuredTextCount);
        var width = GetWidth((string)NameColumn.Header!, longestRows.Select(row => $"{row.Name}  {row.Content?.Description}"));
        if (NameColumn.Width.IsAuto || NameColumn.Width.Value < width)
        {
            NameColumn.Width = new DataGridLength(width);
        }
    }

    private double GetWidth(string header, IEnumerable<string> texts)
    {
        var typeface = new Typeface(FontFamily);
        var textWidth = texts.OrderByDescending(text => text.Length).Take(MeasuredTextCount).Select(text => Measure(text, typeface)).Append(0).Max();

        return Math.Clamp(Math.Max(textWidth + CellPadding, Measure(header, new Typeface(FontFamily, weight: FontWeight.SemiBold)) + HeaderPadding), MinColumnWidth, MaxColumnWidth);
    }

    private double Measure(string text, Typeface typeface)
    {
        return Math.Ceiling(new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, FontSize, foreground: null).WidthIncludingTrailingWhitespace);
    }

    private void ShowOrder()
    {
        _isUpdating = true;

        if (_step!.Order is { } order)
        {
            Objects.SortingModel.Apply([new SortingDescriptor(order.Member is null ? NameColumn.ColumnKey : order.Member, order.IsDescending ? ListSortDirection.Descending : ListSortDirection.Ascending, comparer: System.Collections.Comparer.Default)]);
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
            _step?.Sort(eventArgs.NewDescriptors is [var descriptor, ..] ? new RowOrder(descriptor.ColumnId as MemberKey, descriptor.Direction is ListSortDirection.Descending) : null);
        }
    }

    private void OnStepPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(ComparisonStep.Rows):
                ShowRows();
                break;
            case nameof(ComparisonStep.Columns):
                ShowColumns();
                break;
            case nameof(ComparisonStep.Comparison):
                UpdateCells();
                UpdateNameWidth();
                break;
            case nameof(ComparisonStep.SelectedRow) when !_isUpdating:
                _isUpdating = true;
                ShowSelection();
                _isUpdating = false;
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
        if (_isUpdating || _step is null)
        {
            return;
        }

        _isUpdating = true;
        _step.Select([..Objects.SelectedItems.OfType<InspectorRow>()], Objects.SelectedItem as InspectorRow);
        _isUpdating = false;
    }

    private void OnObjectsColumnReordered(object? sender, DataGridColumnEventArgs eventArgs)
    {
        if (_isUpdating || Inspector is null || eventArgs.Column is not MemberColumn column)
        {
            return;
        }

        var previousColumn = _columns.Values.Where(otherColumn => otherColumn.DisplayIndex < column.DisplayIndex).MaxBy(otherColumn => otherColumn.DisplayIndex);
        Inspector.Comparison.MoveColumn(column.Member.Values.Key, previousColumn?.Member.Values.Key);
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
        if (eventArgs.Source is Visual source && source.FindAncestorOfType<Button>(includeSelf: true) is null && FindRow(source) is { } row)
        {
            Open(row, FindCell(source), isNewWindow: false);
            eventArgs.Handled = true;
        }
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
            await CommandMenu.ShowAsync(Objects, eventArgs, CommandMenu.NoObjects, _ => CreateHeaderGroups(inspector, header));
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
        step.CurrentMember = cell?.Member;
        var menu = new RowMenu(inspector, step, format => Copy(format), this.OpenPage) { Cell = cell is null ? null : new ValueCell(cell.Member, cell.Value) };
        await CommandMenu.ShowAsync(Objects, eventArgs, inspector.DescribeSelectionAsync(), menu.CreateGroups);
    }

    private static IEnumerable<IReadOnlyList<Control>> CreateHeaderGroups(InspectorViewModel inspector, ComparedRow member)
    {
        yield return [CommandMenu.CreateItem(member.IsPinned ? "Unpin" : "Pin", gesture: null, () => member.TogglePinCommand.Execute(null), member.IsPinned ? Symbol.PinOff : Symbol.Pin)];

        yield return
        [
            CommandMenu.CreateItem("Hide Column", gesture: null, () => inspector.Comparison.ChooseColumn(member.Values.Key, isVisible: false)),
            ..inspector.Comparison.Columns.HasHiddenColumns ? [CommandMenu.CreateItem("Show All Columns", gesture: null, inspector.Comparison.ShowAllColumns)] : Array.Empty<Control>()
        ];
    }

    // The application logs an exception of the clipboard
    private async void Copy(CopyFormat? format)
    {
        await this.CopyAsync(await Inspector!.CreateCopyTextAsync(format));
    }

    private void OnKeyDownPreview(object? sender, KeyEventArgs eventArgs)
    {
        if (_step is not { State: not StepState.Replaced } step || step.SelectedRow is not ItemRow row)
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
                step.CurrentMember = FindCurrentCell()?.Member;
                Copy(format: null);
                break;
            case (KeyModifiers.None, Key.F6):
                Inspector?.SelectInRevitCommand.Execute(null);
                break;
            case (KeyModifiers.None, Key.F7):
                Inspector?.ShowInRevitCommand.Execute(null);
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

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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.DataGridSorting;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace RevitLookup.Desktop.Events;

/// <summary>
///     Represents the list of the events with the arguments of the selected one.
/// </summary>
/// <remarks>The view reports the visible rows to its <see cref="EventsViewModel" />, which reads only their arguments.</remarks>
internal sealed partial class EventsView : UserControl
{
    private readonly HashSet<DataGridRow> _rows = [];
    private readonly ColumnDefinition _tableColumn;
    private readonly ColumnDefinition _splitterColumn;
    private readonly ColumnDefinition _argumentsColumn;
    private readonly double _sufficientTableWidth;
    private readonly double _preferredArgumentsWidth;
    private double _proposedArgumentsWidth;
    private bool _isReporting;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EventsView" /> class.
    /// </summary>
    public EventsView()
    {
        InitializeComponent();

        _tableColumn = Halves.ColumnDefinitions[0];
        _splitterColumn = Halves.ColumnDefinitions[1];
        _argumentsColumn = Halves.ColumnDefinitions[2];
        _tableColumn.MinWidth = Table.Margin.Left + Table.Columns.Sum(static column => column.MinWidth);
        _sufficientTableWidth = Table.Margin.Left + Table.Columns.Sum(static column => column.Width.IsStar ? column.MinWidth : column.Width.Value);
        _preferredArgumentsWidth = _argumentsColumn.Width.Value;
        _proposedArgumentsWidth = _preferredArgumentsWidth;

        Table.LoadingRow += OnTableLoadingRow;
        Table.UnloadingRow += OnTableUnloadingRow;
        Table.SortingModel.SortingChanged += OnTableSortingChanged;
        Table.AddHandler(KeyDownEvent, OnTableKeyDownPreview, RoutingStrategies.Tunnel);
        SearchBox.AddHandler(KeyDownEvent, OnSearchBoxKeyDownPreview, RoutingStrategies.Tunnel);
        LayoutUpdated += OnLayoutUpdated;
    }

    private EventsViewModel? ViewModel => DataContext as EventsViewModel;

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        LimitArguments(availableSize.Width);

        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs eventArgs)
    {
        base.OnDataContextChanged(eventArgs);
        ReportSorting();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs eventArgs)
    {
        base.OnDetachedFromVisualTree(eventArgs);
        ReportVisibleRows(isVisible: false);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs eventArgs)
    {
        base.OnKeyDown(eventArgs);

        if (eventArgs is { Handled: false, Key: Key.F, KeyModifiers: KeyModifiers.Control })
        {
            OpenSearch();
            eventArgs.Handled = true;
        }
    }

    /// <inheritdoc />
    /// <remarks>The first letter starts the search.</remarks>
    protected override void OnTextInput(TextInputEventArgs eventArgs)
    {
        base.OnTextInput(eventArgs);

        if (!eventArgs.Handled && !string.IsNullOrWhiteSpace(eventArgs.Text) && !SearchBox.IsKeyboardFocusWithin)
        {
            OpenSearch();
            SearchBox.RaiseEvent(new TextInputEventArgs { RoutedEvent = TextInputEvent, Source = SearchBox, Text = eventArgs.Text });
            eventArgs.Handled = true;
        }
    }

    // In a narrow panel, the arguments give their width to the table until a person changes it
    private void LimitArguments(double width)
    {
        if (!double.IsFinite(width))
        {
            return;
        }

        var halvesWidth = width - _splitterColumn.Width.Value;
        _argumentsColumn.MaxWidth = Math.Max(_argumentsColumn.MinWidth, halvesWidth - _tableColumn.MinWidth);

        if (_argumentsColumn.Width.Value.Equals(_proposedArgumentsWidth))
        {
            _proposedArgumentsWidth = Math.Clamp(halvesWidth - _sufficientTableWidth, _argumentsColumn.MinWidth, _preferredArgumentsWidth);
            _argumentsColumn.Width = new GridLength(_proposedArgumentsWidth);
        }
    }

    private void OpenSearch()
    {
        ViewModel?.OpenSearchCommand.Execute(null);

        // The first layout after the opening makes the text box visible
        UpdateLayout();
        SearchBox.Focus();
        SearchBox.SelectAll();
    }

    // The rows of the view model are in the order from the newest event to the oldest one
    private void ReportSorting()
    {
        var descriptors = Table.SortingModel.Descriptors;
        ViewModel?.IsNewestFirst = descriptors is [] || (descriptors is [{ Direction: ListSortDirection.Descending } descriptor] && descriptor.Comparer == EventRow.TimeComparer);
    }

    private void ReportVisibleRows(bool isVisible)
    {
        if (isVisible || _isReporting)
        {
            _isReporting = isVisible;
            ViewModel?.SetVisibleRows(isVisible ? _rows.OrderBy(row => row.Index).Select(row => row.DataContext).OfType<EventRow>().ToArray() : []);
        }
    }

    private void OnLayoutUpdated(object? sender, EventArgs eventArgs)
    {
        ReportVisibleRows(IsEffectivelyVisible);
    }

    private void OnTableLoadingRow(object? sender, DataGridRowEventArgs eventArgs)
    {
        _rows.Add(eventArgs.Row);
    }

    private void OnTableUnloadingRow(object? sender, DataGridRowEventArgs eventArgs)
    {
        _rows.Remove(eventArgs.Row);
    }

    private void OnTableSortingChanged(object? sender, SortingChangedEventArgs eventArgs)
    {
        ReportSorting();
    }

    private void OnTableDoubleTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (eventArgs.Source is Visual source && source.FindAncestorOfType<DataGridRow>(includeSelf: true) is not null)
        {
            ViewModel?.OpenArgumentsCommand.Execute(null);
        }
    }

    // The table selects the next row with Enter
    private void OnTableKeyDownPreview(object? sender, KeyEventArgs eventArgs)
    {
        if (eventArgs is { Key: Key.Enter, KeyModifiers: KeyModifiers.None })
        {
            ViewModel?.OpenArgumentsCommand.Execute(null);
            eventArgs.Handled = true;
        }
    }

    private void OnSearchButtonClick(object? sender, RoutedEventArgs eventArgs)
    {
        OpenSearch();
    }

    private void OnSearchBoxKeyDownPreview(object? sender, KeyEventArgs eventArgs)
    {
        switch (eventArgs.Key)
        {
            case Key.Escape:
                Table.Focus();
                ViewModel?.TryCancel();
                break;
            case Key.Enter or Key.Down:
                Table.Focus();
                break;
            default:
                return;
        }

        eventArgs.Handled = true;
    }

    // An empty search closes. The menu of the text box also takes the focus, and it pastes into the open search.
    private void OnSearchBoxLostFocus(object? sender, FocusChangedEventArgs eventArgs)
    {
        if (string.IsNullOrEmpty(SearchBox.Text) && SearchBox.ContextFlyout is not { IsOpen: true })
        {
            ViewModel?.CloseSearchCommand.Execute(null);
        }
    }
}

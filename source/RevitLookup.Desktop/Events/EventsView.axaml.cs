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

using Avalonia;
using Avalonia.Controls;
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
    private bool _isReporting;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EventsView" /> class.
    /// </summary>
    public EventsView()
    {
        InitializeComponent();

        Table.LoadingRow += OnTableLoadingRow;
        Table.UnloadingRow += OnTableUnloadingRow;
        Table.AddHandler(KeyDownEvent, OnTableKeyDownPreview, RoutingStrategies.Tunnel);
        SearchBox.AddHandler(KeyDownEvent, OnSearchBoxKeyDownPreview, RoutingStrategies.Tunnel);
        LayoutUpdated += OnLayoutUpdated;
    }

    private EventsViewModel? ViewModel => DataContext as EventsViewModel;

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

    private void OpenSearch()
    {
        ViewModel?.OpenSearchCommand.Execute(null);

        // The first layout after the opening makes the text box visible
        UpdateLayout();
        SearchBox.Focus();
        SearchBox.SelectAll();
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

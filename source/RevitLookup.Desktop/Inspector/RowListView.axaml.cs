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
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Selection;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Shares;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Menus;
using RevitLookup.Desktop.Sections;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Represents the list of the members of an object or the items of a collection.
/// </summary>
/// <remarks>The view reports the visible rows to its <see cref="InspectorStep" />, which reads them first.</remarks>
internal sealed partial class RowListView : UserControl
{
    /// <summary>
    ///     Identifies the <see cref="NameWidth" /> property.
    /// </summary>
    public static readonly DirectProperty<RowListView, double> NameWidthProperty = AvaloniaProperty.RegisterDirect<RowListView, double>(nameof(NameWidth), view => view.NameWidth);

    /// <summary>
    ///     Identifies the <see cref="HasIcons" /> property.
    /// </summary>
    public static readonly StyledProperty<bool> HasIconsProperty = AvaloniaProperty.Register<RowListView, bool>(nameof(HasIcons), defaultValue: true);

    /// <summary>
    ///     The width of the first column for short names.
    /// </summary>
    /// <remarks>Almost three of four public members of the Revit API without parameters are narrower.</remarks>
    private const double MinNameWidth = 160;

    /// <summary>
    ///     The largest width of the first column that the names set.
    /// </summary>
    /// <remarks>The longest name is narrower in 98 of 100 classes of the Revit API.</remarks>
    private const double MaxNameWidth = 300;

    /// <summary>
    ///     The width of the values that the names don't occupy.
    /// </summary>
    /// <remarks>The view of an <see cref="InvalidOperationException" /> has a width of 177 pixels.</remarks>
    private const double MinValueWidth = 184;

    /// <summary>
    ///     The width of the names and the values with icons in a list with a width of 400.
    /// </summary>
    private const double SufficientTextWidth = 296;

    // The list, its items, and the template of a row have these paddings
    private const double RowStart = 36;
    private const double RowEnd = 28;
    private const double IconWidth = 24;
    private const double GapWidth = 16;

    private const double RowHeight = 32;

    /// <summary>
    ///     The key of the resource with the time between a <see cref="Skeleton" /> and its bar.
    /// </summary>
    private const string PendingDelayKey = "SkeletonDelay";

    private double? _chosenNameWidth;
    private bool _isNewWindowClick;
    private bool _isUpdatingRows;
    private double _longestNameWidth;
    private InspectorStep? _step;
    private Range? _visibleRange;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RowListView" /> class.
    /// </summary>
    public RowListView()
    {
        InitializeComponent();
        DataTemplates.AddRange(new ContentTemplates());

        List.LayoutUpdated += OnListLayoutUpdated;
        AddHandler(PointerPressedEvent, OnPointerPressedPreview, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, OnPointerReleasedPreview, RoutingStrategies.Tunnel);
        AddHandler(Button.ClickEvent, OnButtonClick, RoutingStrategies.Bubble);
        AddHandler(DoubleTappedEvent, OnRowDoubleTapped, RoutingStrategies.Bubble);
        AddHandler(KeyDownEvent, OnKeyDownPreview, RoutingStrategies.Tunnel);
    }

    /// <summary>
    ///     Gets the width of the first column.
    /// </summary>
    public double NameWidth { get; private set => SetAndRaise(NameWidthProperty, ref field, value); } = MinNameWidth;

    /// <summary>
    ///     Gets or sets a value indicating whether the rows show the kinds of the members.
    /// </summary>
    public bool HasIcons
    {
        get => GetValue(HasIconsProperty);
        set => SetValue(HasIconsProperty, value);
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
            _step.ScrollOffset = List.Scroll?.Offset.Y ?? 0;
            _step.PropertyChanged -= OnStepPropertyChanged;
            _step.RowRequested -= OnStepRowRequested;
            _step.DetailsRequested -= OnStepDetailsRequested;
        }

        _step = DataContext as InspectorStep;
        _longestNameWidth = 0;

        ShowPendingRows();
        ShowRows();
        if (_step is null)
        {
            return;
        }

        _step.PropertyChanged += OnStepPropertyChanged;
        _step.RowRequested += OnStepRowRequested;
        _step.DetailsRequested += OnStepDetailsRequested;
        UpdateLongestName();
        ScrollTo(_step.ScrollOffset);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == BoundsProperty || change.Property == HasIconsProperty)
        {
            UpdateNameWidth();
        }

        if (change.Property == BoundsProperty || change.Property == InspectorProperty)
        {
            UpdateVisibleRowCount();
        }
    }

    private void UpdateVisibleRowCount()
    {
        var rowCount = (int)Math.Ceiling(Bounds.Height / RowHeight);

        Inspector?.VisibleRowCount = rowCount;
        if (PendingRows.ItemCount != rowCount)
        {
            PendingRows.ItemsSource = Enumerable.Range(0, rowCount).ToArray();
        }
    }

    private void ShowPendingRows()
    {
        // A bar reads its delay when it becomes visible
        if (_step is { IsDelayed: true })
        {
            Resources[PendingDelayKey] = TimeSpan.Zero;
        }
        else
        {
            Resources.Remove(PendingDelayKey);
        }

        PendingRows.IsVisible = _step is { IsPending: true };
    }

    private void ShowRows()
    {
        var hasFocus = List.IsKeyboardFocusWithin;

        _isUpdatingRows = true;
        List.ItemsSource = _step?.Rows;
        ShowSelection();
        _isUpdatingRows = false;
        _visibleRange = null;

        // The focused row can be absent from the new rows
        if (hasFocus)
        {
            List.Focus();
        }
    }

    // An assignment to the property of the list deselects the other rows
    private void Select(IReadOnlyList<InspectorRow> rows, InspectorRow? mainRow)
    {
        _isUpdatingRows = true;
        _step!.Select(rows, mainRow);
        _isUpdatingRows = false;
    }

    private void ShowSelection()
    {
        List.SelectedItem = _step?.SelectedRow;

        if (_step is not { SelectedRows.Count: > 1 })
        {
            return;
        }

        var selectedRows = _step.SelectedRows.ToHashSet();
        using var batch = List.Selection.BatchUpdate();

        foreach (var (index, row) in _step.Rows.Index())
        {
            if (selectedRows.Contains(row))
            {
                List.Selection.Select(index);
            }
        }
    }

    private void ScrollTo(double offset)
    {
        if (List.Scroll is not ScrollViewer scrollViewer)
        {
            return;
        }

        // The extent of the new rows limits the offset
        scrollViewer.Offset = default;
        List.UpdateLayout();
        scrollViewer.Offset = new Vector(0, offset);
    }

    private void UpdateLongestName()
    {
        var typeface = new Typeface(FontFamily);
        var widths = _step!.LongestNames.Select(name => new FormattedText(name, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, FontSize, foreground: null).WidthIncludingTrailingWhitespace);
        _longestNameWidth = Math.Ceiling(widths.Append(_longestNameWidth).Max());

        UpdateNameWidth();
    }

    private void UpdateNameWidth()
    {
        var nameStart = RowStart + (HasIcons ? IconWidth : 0);
        var textWidth = Bounds.Width - nameStart - GapWidth - RowEnd;

        // A narrower list gives the names and the values the same share as the list with a sufficient width
        var sharedWidth = Math.Min(Math.Floor(textWidth * MinNameWidth / SufficientTextWidth), MinNameWidth);
        var maxWidth = Math.Max(textWidth - MinValueWidth, sharedWidth);
        var width = _chosenNameWidth ?? Math.Clamp(_longestNameWidth, MinNameWidth, MaxNameWidth);

        NameWidth = Math.Clamp(width, MinNameWidth / 2, Math.Max(maxWidth, MinNameWidth / 2));
        NameSplitter.Margin = new Thickness(nameStart + NameWidth + (GapWidth - NameSplitter.Width) / 2, 0, 0, 0);
    }

    private void OnListLayoutUpdated(object? sender, EventArgs eventArgs)
    {
        if (_step is null || List.ItemsPanelRoot is not VirtualizingStackPanel panel)
        {
            return;
        }

        var range = panel.FirstRealizedIndex < 0 ? default : panel.FirstRealizedIndex..(panel.LastRealizedIndex + 1);
        if (range.Equals(_visibleRange))
        {
            return;
        }

        _visibleRange = range;
        _step.SetVisibleRange(range);
    }

    private void OnStepPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(InspectorStep.Rows):
                ShowRows();
                break;
            case nameof(InspectorStep.IsPending):
                ShowPendingRows();
                break;
            case nameof(InspectorStep.LongestNames):
                UpdateLongestName();
                break;
            case nameof(InspectorStep.SelectedRow) when !_isUpdatingRows && ReferenceEquals(List.ItemsSource, _step!.Rows):
                List.SelectedItem = _step!.SelectedRow;
                break;
        }
    }

    private void OnStepRowRequested(object? sender, InspectorRow row)
    {
        List.ScrollIntoView(row);
        List.UpdateLayout();
        List.ContainerFromItem(row)?.Focus();
    }

    private void OnStepDetailsRequested(object? sender, EventArgs eventArgs)
    {
        this.FindAncestorOfType<SectionLayout>()?.ShowDetails();
    }

    private void OnListSelectionChanged(object? sender, SelectionChangedEventArgs eventArgs)
    {
        if (_isUpdatingRows || _step is null)
        {
            return;
        }

        Select(List.Selection.SelectedItems.OfType<InspectorRow>().ToArray(), List.SelectedItem as InspectorRow);
    }

    // A click changes neither the previous object nor its selection while Revit reads the next one
    private void OnPointerPressedPreview(object? sender, PointerPressedEventArgs eventArgs)
    {
        eventArgs.Handled = IsReplaced() && eventArgs.Source is Visual source && FindRow(source) is not null;
    }

    // The click of a button has no modifiers, and the release of the pointer before it has them
    private void OnPointerReleasedPreview(object? sender, PointerReleasedEventArgs eventArgs)
    {
        _isNewWindowClick = eventArgs.KeyModifiers is KeyModifiers.Control;
    }

    private void OnButtonClick(object? sender, RoutedEventArgs eventArgs)
    {
        if (_isNewWindowClick && eventArgs.Source is Button { Command: not null } button)
        {
            switch (button.DataContext)
            {
                case LinkValue or ItemRow:
                    eventArgs.Handled = OpenInNewWindow(FindRow(button));
                    break;
                case ShareSegment share when FindRow(button) is ComparedRow member:
                    member.FilterInNewWindow(share.Values);
                    eventArgs.Handled = true;
                    break;
            }
        }

        _isNewWindowClick = false;
    }

    private void OnRowDoubleTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (eventArgs.Source is Visual source && !ValueEditorView.Contains(source) && source.FindAncestorOfType<Button>(includeSelf: true) is null)
        {
            var row = FindRow(source);
            eventArgs.Handled = row is not (MemberRow { CanOpen: true } or ComparedRow { CanOpen: true }) && Edit(row) || Open(row);
        }
    }

    private async void OnListContextRequested(object? sender, ContextRequestedEventArgs eventArgs)
    {
        if (Inspector is not { } inspector || _step is not { State: not StepState.Replaced } step || eventArgs.Source is not Visual source || FindRow(source) is not { } row || row is GroupRow)
        {
            return;
        }

        eventArgs.Handled = true;

        Select(step.SelectedRows, row);

        var menu = new RowMenu(inspector, step, format => Copy(format), this.OpenPage);
        await CommandMenu.ShowAsync(List, eventArgs, inspector.DescribeSelectionAsync(), menu.CreateGroups);
    }

    // The application logs an exception of the clipboard
    private async void Copy(CopyFormat? format)
    {
        await this.CopyAsync(await Inspector!.CreateCopyTextAsync(format));
    }

    private void OnKeyDownPreview(object? sender, KeyEventArgs eventArgs)
    {
        if (ValueEditorView.Contains(eventArgs.Source))
        {
            return;
        }

        if (IsReplaced() && IsKeyOfRows(eventArgs))
        {
            eventArgs.Handled = true;
            return;
        }

        eventArgs.Handled = (eventArgs.KeyModifiers, eventArgs.Key) switch
        {
            (KeyModifiers.None, Key.Enter) => Open(_step?.SelectedRow) || Evaluate(_step?.SelectedRow),
            (KeyModifiers.Shift, Key.Enter) => OpenInNewWindow(_step?.SelectedRow),
            (KeyModifiers.None, Key.F2) => Edit(_step?.SelectedRow),
            (KeyModifiers.None, Key.F8) => Repeat(_step?.SelectedRow),
            (KeyModifiers.Alt, Key.F8) => EvaluateInTransaction(_step?.SelectedRow),
            (KeyModifiers.Control, Key.C) => CopySelection(),
            (KeyModifiers.None, Key.F6) => Execute(Inspector?.SelectInRevitCommand),
            (KeyModifiers.None, Key.F7) => Execute(Inspector?.ShowInRevitCommand),
            (KeyModifiers.None, Key.Delete) => Execute(Inspector?.DeleteCommand),
            _ => false
        };
    }

    private bool CopySelection()
    {
        if (_step?.SelectedRow is null or GroupRow)
        {
            return false;
        }

        Copy(format: null);

        return true;
    }

    private bool Execute(ICommand? command)
    {
        if (command is null || _step?.SelectedRow is null)
        {
            return false;
        }

        command.Execute(null);

        return true;
    }

    private bool Edit(InspectorRow? row)
    {
        if (row is not DeclaredRow { CanEdit: true })
        {
            return false;
        }

        Inspector?.EditValueCommand.Execute(row);

        return true;
    }

    private bool IsReplaced()
    {
        return _step is { State: StepState.Replaced };
    }

    // The other keys act on the requested object or on the window
    private static bool IsKeyOfRows(KeyEventArgs eventArgs)
    {
        return (eventArgs.KeyModifiers, eventArgs.Key) is (_, Key.Enter or Key.Space or Key.F8 or Key.Up or Key.Down or Key.PageUp or Key.PageDown or Key.Home or Key.End) or (KeyModifiers.Control, Key.A or Key.C);
    }

    private static InspectorRow? FindRow(Visual source)
    {
        return source.FindAncestorOfType<ListBoxItem>(includeSelf: true)?.Content as InspectorRow;
    }

    private static bool Open(InspectorRow? row)
    {
        switch (row)
        {
            case GroupRow group:
                group.ToggleCommand.Execute(null);
                return true;
            case MemberRow { CanOpen: true } member:
                member.OpenCommand.Execute(null);
                return true;
            case MemberRow { IsParameter: true } parameter:
                parameter.OpenParameter(isNewWindow: false);
                return true;
            case ComparedRow { CanOpen: true } member:
                member.OpenCommand.Execute(null);
                return true;
            case ItemRow { CanOpen: true } item:
                item.OpenCommand.Execute(null);
                return true;
            default:
                return false;
        }
    }

    private static bool OpenInNewWindow(InspectorRow? row)
    {
        switch (row)
        {
            case MemberRow { CanOpen: true } member:
                member.OpenInNewWindow();
                return true;
            case MemberRow { IsParameter: true } parameter:
                parameter.OpenParameter(isNewWindow: true);
                return true;
            case ComparedRow { CanOpen: true } member:
                member.OpenInNewWindow();
                return true;
            case ItemRow { CanOpen: true } item:
                item.OpenInNewWindow();
                return true;
            default:
                return false;
        }
    }

    private static bool Evaluate(InspectorRow? row)
    {
        return row is MemberRow { CanEvaluate: true } or MemberRow { RequiresArguments: true } && Repeat(row);
    }

    private static bool Repeat(InspectorRow? row)
    {
        if (row is not MemberRow { CanRepeat: true } member)
        {
            return false;
        }

        member.EvaluateCommand.Execute(null);

        return true;
    }

    private static bool EvaluateInTransaction(InspectorRow? row)
    {
        if (row is not MemberRow { CanRepeat: true } member)
        {
            return false;
        }

        member.EvaluateInTransaction();

        return true;
    }

    private void OnNameSplitterDragDelta(object? sender, VectorEventArgs eventArgs)
    {
        _chosenNameWidth = NameWidth + eventArgs.Vector.X;
        UpdateNameWidth();
    }

    private void OnNameSplitterDoubleTapped(object? sender, TappedEventArgs eventArgs)
    {
        _chosenNameWidth = null;
        UpdateNameWidth();
    }
}

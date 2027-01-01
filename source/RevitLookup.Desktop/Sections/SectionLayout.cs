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
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;

namespace RevitLookup.Desktop.Sections;

/// <summary>
///     Represents the islands of a section and the tools above them.
/// </summary>
/// <remarks>
///     <para>The content is in the middle. A section adds a left pane, a right pane, both, or none of them.</para>
///     <para>The right pane hides in a narrow window. The control remembers the choice of a person separately for a wide and a narrow window.</para>
///     <para>If a person opens the right pane in a narrow window, both panes become narrower in proportion to their widths.</para>
/// </remarks>
[TemplatePart(RootPartName, typeof(Grid))]
[TemplatePart(LeftPanePresenterPartName, typeof(ContentPresenter))]
[TemplatePart(LeftPaneToolbarPartName, typeof(SearchToolbar))]
[PseudoClasses(HasLeftPanePseudoClass, HasRightPanePseudoClass)]
internal sealed partial class SectionLayout : ContentControl
{
    private const string RootPartName = "PART_Root";
    private const string LeftPanePresenterPartName = "PART_LeftPanePresenter";
    private const string LeftPaneToolbarPartName = "PART_LeftPaneToolbar";
    private const string HasLeftPanePseudoClass = ":has-left-pane";
    private const string HasRightPanePseudoClass = ":has-right-pane";

    /// <summary>
    ///     The height of the title bar of a window and of the tools above the islands.
    /// </summary>
    /// <remarks>The closed menu of a window has the same width.</remarks>
    public const double HeaderHeight = 48;

    /// <summary>
    ///     The minimum width and the minimum height of an island.
    /// </summary>
    /// <remarks>The smallest window has the height for an island of a section and the panel below it.</remarks>
    public const double MinIslandSize = 170;

    /// <summary>
    ///     The width of the content that is sufficient for the names and the values of the members.
    /// </summary>
    /// <remarks>A section without space for this width and both panes hides the right pane.</remarks>
    public const double SufficientContentWidth = 400;

    /// <summary>
    ///     The gap between two islands.
    /// </summary>
    public static readonly GridLength IslandGap = new(4);

    /// <summary>
    ///     The width of the left pane until a person changes it.
    /// </summary>
    public static readonly GridLength DefaultLeftPaneWidth = new(328);

    /// <summary>
    ///     The width of the right pane until a person changes it.
    /// </summary>
    public static readonly GridLength DefaultRightPaneWidth = new(312);

    private Control?[] _leftPaneParts = [];
    private Island? _leftIsland;
    private Island? _rightIsland;
    private ColumnDefinition? _contentColumn;
    private bool _isNarrow;
    private bool _isRightPaneVisibleInNarrowWindow;

    /// <summary>
    ///     Gets or sets the name of the section above the first island.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Header { get; set; }

    /// <summary>
    ///     Gets or sets the content of the left pane.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? LeftPane { get; set; }

    /// <summary>
    ///     Gets or sets the data template that renders <see cref="LeftPane" />.
    /// </summary>
    [GeneratedStyledProperty]
    public partial IDataTemplate? LeftPaneTemplate { get; set; }

    /// <summary>
    ///     Gets or sets the tools above the left pane.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? LeftPaneTools { get; set; }

    /// <summary>
    ///     Gets or sets the data template that renders <see cref="LeftPaneTools" />.
    /// </summary>
    [GeneratedStyledProperty]
    public partial IDataTemplate? LeftPaneToolsTemplate { get; set; }

    /// <summary>
    ///     Gets or sets the search of the left pane, which covers <see cref="Header" /> and <see cref="LeftPaneTools" /> while it is open.
    /// </summary>
    [GeneratedStyledProperty]
    public partial TextBox? LeftPaneSearchBox { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether <see cref="LeftPaneSearchBox" /> is open.
    /// </summary>
    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsLeftPaneSearchOpen { get; set; }

    /// <summary>
    ///     Gets or sets the tools above the content.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? Tools { get; set; }

    /// <summary>
    ///     Gets or sets the data template that renders <see cref="Tools" />.
    /// </summary>
    [GeneratedStyledProperty]
    public partial IDataTemplate? ToolsTemplate { get; set; }

    /// <summary>
    ///     Gets or sets the content of the right pane, which describes the selection.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? RightPane { get; set; }

    /// <summary>
    ///     Gets or sets the data template that renders <see cref="RightPane" />.
    /// </summary>
    [GeneratedStyledProperty]
    public partial IDataTemplate? RightPaneTemplate { get; set; }

    /// <summary>
    ///     Gets or sets the search of the section, which <see cref="FocusSearch" /> focuses.
    /// </summary>
    [GeneratedStyledProperty]
    public partial InputElement? SearchBox { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the right pane is visible.
    /// </summary>
    [GeneratedStyledProperty(DefaultValue = true, DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsRightPaneVisible { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the right pane is visible in a window that is wide enough for it.
    /// </summary>
    [GeneratedStyledProperty(DefaultValue = true, DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsRightPaneVisibleInWideWindow { get; set; }

    /// <summary>
    ///     Gets the part that contains the keyboard focus.
    /// </summary>
    /// <value><see cref="SectionPart.Content" /> if no control has the focus.</value>
    public SectionPart FocusedPart => _leftPaneParts.Any(part => part is { IsKeyboardFocusWithin: true }) ? SectionPart.LeftPane : SectionPart.Content;

    /// <summary>
    ///     Shows or hides the right pane.
    /// </summary>
    public void ToggleRightPane()
    {
        if (RightPane is not null)
        {
            SetCurrentValue(IsRightPaneVisibleProperty, !IsRightPaneVisible);
        }
    }

    /// <summary>
    ///     Shows the right pane.
    /// </summary>
    public void ShowRightPane()
    {
        if (RightPane is not null)
        {
            SetCurrentValue(IsRightPaneVisibleProperty, true);
        }
    }

    /// <summary>
    ///     Moves the focus to the search of the section.
    /// </summary>
    public void FocusSearch()
    {
        if (SearchBox?.FindAncestorOfType<SearchToolbar>() is { } toolbar)
        {
            toolbar.OpenSearch();
        }
        else
        {
            SearchBox?.Focus(NavigationMethod.Directional);
        }
    }

    /// <summary>
    ///     Opens the search of the left pane and selects its text.
    /// </summary>
    public void OpenLeftPaneSearch()
    {
        if (LeftPaneSearchBox is not null)
        {
            SetCurrentValue(IsLeftPaneSearchOpenProperty, true);
            LeftPaneSearchBox.Focus();
            LeftPaneSearchBox.SelectAll();
        }
    }

    /// <summary>
    ///     Enters a text into the search of the half with the keyboard focus.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true" /> if the half has a search; otherwise, <see langword="false" />.</returns>
    public bool StartSearch(string text)
    {
        var isLeftPane = FocusedPart is SectionPart.LeftPane;
        if ((isLeftPane ? LeftPaneSearchBox : SearchBox) is not { } searchBox)
        {
            return false;
        }

        if (isLeftPane)
        {
            OpenLeftPaneSearch();
        }
        else
        {
            FocusSearch();
        }

        searchBox.RaiseEvent(new TextInputEventArgs { RoutedEvent = TextInputEvent, Source = searchBox, Text = text });

        return true;
    }

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs eventArgs)
    {
        base.OnApplyTemplate(eventArgs);

        _leftPaneParts = [eventArgs.NameScope.Find<ContentPresenter>(LeftPanePresenterPartName), eventArgs.NameScope.Find<SearchToolbar>(LeftPaneToolbarPartName)];

        var columns = eventArgs.NameScope.Find<Grid>(RootPartName)?.ColumnDefinitions;
        _leftIsland = columns is null ? null : new Island(columns[0], columns[1]);
        _rightIsland = columns is null ? null : new Island(columns[4], columns[3]);
        _contentColumn = columns?[2];

        UpdateIslands();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == BoundsProperty)
        {
            UpdateIsNarrow();
            UpdateIslandMaxWidths();
        }
        else if (change.Property == IsRightPaneVisibleProperty)
        {
            SaveRightPaneVisibility(change.GetNewValue<bool>());
            UpdateIslands();
        }
        else if (change.Property == IsRightPaneVisibleInWideWindowProperty)
        {
            UpdateRightPaneVisibility();
        }
        else if (change.Property == LeftPaneProperty || change.Property == RightPaneProperty)
        {
            UpdateIslands();
        }
    }

    private void UpdateIsNarrow()
    {
        if (_leftIsland is null || _rightIsland is null || Bounds.Width <= 0)
        {
            return;
        }

        var leftWidth = LeftPane is null ? 0 : _leftIsland.ChosenWidth + _leftIsland.GapWidth;
        _isNarrow = Bounds.Width < leftWidth + SufficientContentWidth + _rightIsland.GapWidth + _rightIsland.ChosenWidth;

        UpdateRightPaneVisibility();
    }

    private void UpdateRightPaneVisibility()
    {
        SetCurrentValue(IsRightPaneVisibleProperty, _isNarrow ? _isRightPaneVisibleInNarrowWindow : IsRightPaneVisibleInWideWindow);
    }

    private void SaveRightPaneVisibility(bool isVisible)
    {
        if (_isNarrow)
        {
            _isRightPaneVisibleInNarrowWindow = isVisible;
        }
        else
        {
            SetCurrentValue(IsRightPaneVisibleInWideWindowProperty, isVisible);
        }
    }

    private void UpdateIslands()
    {
        PseudoClasses.Set(HasLeftPanePseudoClass, LeftPane is not null);
        PseudoClasses.Set(HasRightPanePseudoClass, RightPane is not null);

        _leftIsland?.SetIsVisible(LeftPane is not null);
        _rightIsland?.SetIsVisible(RightPane is not null && IsRightPaneVisible);

        UpdateIslandMaxWidths();
    }

    private void UpdateIslandMaxWidths()
    {
        if (_leftIsland is null || _rightIsland is null || _contentColumn is null || Bounds.Width <= 0)
        {
            return;
        }

        var width = Bounds.Width - (_leftIsland.IsVisible ? _leftIsland.GapWidth : 0) - (_rightIsland.IsVisible ? _rightIsland.GapWidth : 0);
        var minLeftWidth = _leftIsland.IsVisible ? MinIslandSize : 0;
        var minRightWidth = _rightIsland.IsVisible ? MinIslandSize : 0;

        _contentColumn.MinWidth = Math.Clamp(width - minLeftWidth - minRightWidth, MinIslandSize, SufficientContentWidth);

        var islandsWidth = width - _contentColumn.MinWidth;
        if (_leftIsland.IsVisible && _rightIsland.IsVisible && _leftIsland.ChosenWidth + _rightIsland.ChosenWidth > islandsWidth)
        {
            DistributeWidth(_leftIsland, _rightIsland, islandsWidth);
        }
        else
        {
            _leftIsland.SetMaxWidth(islandsWidth - minRightWidth);
            _rightIsland.SetMaxWidth(islandsWidth - minLeftWidth);
        }
    }

    private void DistributeWidth(Island left, Island right, double width)
    {
        var frequency = LayoutHelper.RoundLayoutValue(width * left.ChosenWidth / (left.ChosenWidth + right.ChosenWidth), LayoutHelper.GetLayoutScale(this));
        var leftWidth = Math.Max(Math.Min(frequency, width - MinIslandSize), MinIslandSize);

        left.SetMaxWidth(leftWidth);
        right.SetMaxWidth(width - leftWidth);
    }

    /// <summary>
    ///     Represents the column of an island and the gap beside it.
    /// </summary>
    /// <param name="column">The column of the island.</param>
    /// <param name="gap">The column with the splitter.</param>
    private sealed class Island(ColumnDefinition column, ColumnDefinition gap)
    {
        private readonly GridLength _gapWidth = gap.Width;
        private GridLength _width = column.Width;

        /// <summary>
        ///     Gets a value indicating whether the island is visible.
        /// </summary>
        public bool IsVisible { get; private set; } = true;

        /// <summary>
        ///     Gets the width that a person chose, which can be larger than the visible one.
        /// </summary>
        public double ChosenWidth => IsVisible ? column.Width.Value : _width.Value;

        /// <summary>
        ///     Gets the width of the visible gap.
        /// </summary>
        public double GapWidth => _gapWidth.Value;

        /// <summary>
        ///     Shows the island with its last width or removes its place.
        /// </summary>
        /// <param name="isVisible">A value indicating whether the island is visible.</param>
        public void SetIsVisible(bool isVisible)
        {
            if (isVisible == IsVisible)
            {
                return;
            }

            if (IsVisible)
            {
                _width = column.Width;
            }

            IsVisible = isVisible;
            column.MinWidth = isVisible ? MinIslandSize : 0;
            column.Width = isVisible ? _width : new GridLength(0);
            gap.Width = isVisible ? _gapWidth : new GridLength(0);
        }

        /// <summary>
        ///     Limits the width of the island.
        /// </summary>
        /// <param name="maxWidth">The width of the section without the minimum of the other islands.</param>
        public void SetMaxWidth(double maxWidth)
        {
            column.MaxWidth = Math.Max(MinIslandSize, maxWidth);
        }
    }
}

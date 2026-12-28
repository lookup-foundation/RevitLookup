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
using Avalonia.Data;
using Avalonia.Input;

namespace RevitLookup.Desktop.Sections;

/// <summary>
///     Represents the islands of a section and the tools above them.
/// </summary>
/// <remarks>
///     <para>The content is in the middle. A section adds a side island, an island with details, both, or none of them.</para>
///     <para>The details hide in a narrow window. The control remembers the choice of a person separately for a wide and a narrow window.</para>
///     <para>If a person opens the details in a narrow window, both islands at the sides become narrower in proportion to their widths.</para>
/// </remarks>
[TemplatePart(RootPartName, typeof(Grid))]
[TemplatePart(SidePresenterPartName, typeof(ContentPresenter))]
[TemplatePart(SideToolsPresenterPartName, typeof(ContentPresenter))]
[TemplatePart(SideSearchPresenterPartName, typeof(ContentPresenter))]
[PseudoClasses(HasSidePseudoClass, HasDetailsPseudoClass, HasFooterPseudoClass, SideSearchOpenPseudoClass)]
internal sealed partial class SectionLayout : ContentControl
{
    private const string RootPartName = "PART_Root";
    private const string SidePresenterPartName = "PART_SidePresenter";
    private const string SideToolsPresenterPartName = "PART_SideToolsPresenter";
    private const string SideSearchPresenterPartName = "PART_SideSearchPresenter";
    private const string HasSidePseudoClass = ":has-side";
    private const string HasDetailsPseudoClass = ":has-details";
    private const string HasFooterPseudoClass = ":has-footer";
    private const string SideSearchOpenPseudoClass = ":side-search-open";

    /// <summary>
    ///     The width of the content that is sufficient for the names and the values of the members.
    /// </summary>
    private const double SufficientContentWidth = 400;

    /// <summary>
    ///     The minimum width of an island, which the columns of the template also have.
    /// </summary>
    private const double MinIslandWidth = 170;

    private ContentPresenter?[] _sidePresenters = [];
    private Island? _side;
    private Island? _details;
    private bool _isNarrow;
    private bool _hasDetailsInNarrowWindow;

    /// <summary>
    ///     Gets or sets the name of the section above the first island.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? Header { get; set; }

    /// <summary>
    ///     Gets or sets the content of the island at the left.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? Side { get; set; }

    /// <summary>
    ///     Gets or sets the tools above the island at the left.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? SideTools { get; set; }

    /// <summary>
    ///     Gets or sets the search of the island at the left, which covers <see cref="Header" /> and <see cref="SideTools" /> while it is open.
    /// </summary>
    [GeneratedStyledProperty]
    public partial TextBox? SideSearchBox { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether <see cref="SideSearchBox" /> is open.
    /// </summary>
    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsSideSearchOpen { get; set; }

    /// <summary>
    ///     Gets or sets the tools above the content.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? Tools { get; set; }

    /// <summary>
    ///     Gets or sets the content of the island at the right, which describes the selection.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? Details { get; set; }

    /// <summary>
    ///     Gets or sets the bar below the islands.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? Footer { get; set; }

    /// <summary>
    ///     Gets or sets the search of the section, which <see cref="FocusSearch" /> focuses.
    /// </summary>
    [GeneratedStyledProperty]
    public partial InputElement? SearchBox { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the island at the right is visible.
    /// </summary>
    [GeneratedStyledProperty(DefaultValue = true, DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsDetailsVisible { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether a person wants to see the island at the right in a window that is wide enough for it.
    /// </summary>
    [GeneratedStyledProperty(DefaultValue = true, DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsDetailsVisibleInWideWindow { get; set; }

    /// <summary>
    ///     Gets the part that contains the keyboard focus.
    /// </summary>
    /// <value><see cref="SectionPart.Content" /> if no control has the focus.</value>
    public SectionPart FocusedPart => _bottomPresenter is { IsKeyboardFocusWithin: true } ? SectionPart.Bottom : _sidePresenters.Any(presenter => presenter is { IsKeyboardFocusWithin: true }) ? SectionPart.Side : SectionPart.Content;

    /// <summary>
    ///     Shows or hides the island at the right.
    /// </summary>
    public void ToggleDetails()
    {
        if (Details is not null)
        {
            SetCurrentValue(IsDetailsVisibleProperty, !IsDetailsVisible);
        }
    }

    /// <summary>
    ///     Moves the focus to the search of the section.
    /// </summary>
    public void FocusSearch()
    {
        SearchBox?.Focus(NavigationMethod.Directional);
    }

    /// <summary>
    ///     Opens the search of the island at the left and selects its text.
    /// </summary>
    public void OpenSideSearch()
    {
        if (SideSearchBox is not null)
        {
            SetCurrentValue(IsSideSearchOpenProperty, true);
            SideSearchBox.Focus();
            SideSearchBox.SelectAll();
        }
    }

    /// <summary>
    ///     Enters a text into the search of the half with the keyboard focus.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true" /> if the half has a search; otherwise, <see langword="false" />.</returns>
    public bool StartSearch(string text)
    {
        var isSide = FocusedPart is SectionPart.Side;
        if ((isSide ? SideSearchBox : SearchBox) is not { } searchBox)
        {
            return false;
        }

        if (isSide)
        {
            OpenSideSearch();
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

        _sidePresenters =
        [
            eventArgs.NameScope.Find<ContentPresenter>(SidePresenterPartName),
            eventArgs.NameScope.Find<ContentPresenter>(SideToolsPresenterPartName),
            eventArgs.NameScope.Find<ContentPresenter>(SideSearchPresenterPartName)
        ];

        var columns = eventArgs.NameScope.Find<Grid>(RootPartName)?.ColumnDefinitions;
        _side = columns is null ? null : new Island(columns[0], columns[1]);
        _details = columns is null ? null : new Island(columns[4], columns[3]);

        UpdateIslands();
        ApplyBottomTemplate(eventArgs.NameScope);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == BoundsProperty)
        {
            UpdateIsNarrow();
            LimitIslands();
            LimitBottom();
        }
        else if (change.Property == BottomProperty || change.Property == IsBottomVisibleProperty || change.Property == BottomHeightProperty)
        {
            UpdateBottom();
        }
        else if (change.Property == IsSideSearchOpenProperty)
        {
            UpdateSideSearch(change.GetNewValue<bool>());
        }
        else if (change.Property == IsDetailsVisibleProperty)
        {
            RememberDetails(change.GetNewValue<bool>());
            UpdateIslands();
        }
        else if (change.Property == IsDetailsVisibleInWideWindowProperty)
        {
            UpdateDetailsVisibility();
        }
        else if (change.Property == SideProperty || change.Property == DetailsProperty)
        {
            UpdateIslands();
        }
        else if (change.Property == FooterProperty)
        {
            PseudoClasses.Set(HasFooterPseudoClass, change.NewValue is not null);
        }
    }

    private void UpdateSideSearch(bool isOpen)
    {
        PseudoClasses.Set(SideSearchOpenPseudoClass, isOpen);

        if (isOpen && SideSearchBox is not null)
        {
            // The first layout after the opening adds the text box to the window
            UpdateLayout();
            SideSearchBox.Focus();
            SideSearchBox.CaretIndex = SideSearchBox.Text?.Length ?? 0;
        }
    }

    private void UpdateIsNarrow()
    {
        if (_side is null || _details is null || Bounds.Width <= 0)
        {
            return;
        }

        var sideWidth = Side is null ? 0 : _side.ChosenWidth;
        _isNarrow = Bounds.Width < sideWidth + SufficientContentWidth + _details.ChosenWidth;

        UpdateDetailsVisibility();
    }

    private void UpdateDetailsVisibility()
    {
        SetCurrentValue(IsDetailsVisibleProperty, _isNarrow ? _hasDetailsInNarrowWindow : IsDetailsVisibleInWideWindow);
    }

    private void RememberDetails(bool isVisible)
    {
        if (_isNarrow)
        {
            _hasDetailsInNarrowWindow = isVisible;
        }
        else
        {
            SetCurrentValue(IsDetailsVisibleInWideWindowProperty, isVisible);
        }
    }

    private void UpdateIslands()
    {
        PseudoClasses.Set(HasSidePseudoClass, Side is not null);
        PseudoClasses.Set(HasDetailsPseudoClass, Details is not null);

        _side?.SetIsVisible(Side is not null);
        _details?.SetIsVisible(Details is not null && IsDetailsVisible);

        LimitIslands();
    }

    // The islands at the sides give their width to the content when the window becomes narrower
    private void LimitIslands()
    {
        if (_side is null || _details is null || Bounds.Width <= 0)
        {
            return;
        }

        if (_isNarrow && _side.IsVisible && _details.IsVisible)
        {
            ShareWidth(_side, _details, Bounds.Width - SufficientContentWidth - _side.GapWidth - _details.GapWidth);
            return;
        }

        var detailsWidth = _details.IsVisible ? MinIslandWidth + _details.GapWidth : 0;
        _side.SetMaxWidth(Bounds.Width - MinIslandWidth - _side.GapWidth - detailsWidth);

        var sideWidth = _side.IsVisible ? _side.Width + _side.GapWidth : 0;
        _details.SetMaxWidth(Bounds.Width - MinIslandWidth - _details.GapWidth - sideWidth);
    }

    private static void ShareWidth(Island side, Island details, double width)
    {
        var sideWidth = Math.Min(width * side.ChosenWidth / (side.ChosenWidth + details.ChosenWidth), width - MinIslandWidth);

        side.SetMaxWidth(sideWidth);
        details.SetMaxWidth(width - Math.Max(sideWidth, MinIslandWidth));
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
        ///     Gets the width of the visible island.
        /// </summary>
        public double Width => Math.Min(ChosenWidth, column.MaxWidth);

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
            column.MinWidth = isVisible ? MinIslandWidth : 0;
            column.Width = isVisible ? _width : new GridLength(0);
            gap.Width = isVisible ? _gapWidth : new GridLength(0);
        }

        /// <summary>
        ///     Limits the width of the island.
        /// </summary>
        /// <param name="maxWidth">The width of the section without the minimum of the other islands.</param>
        public void SetMaxWidth(double maxWidth)
        {
            column.MaxWidth = Math.Max(MinIslandWidth, maxWidth);
        }
    }
}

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
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace RevitLookup.Desktop.Sections;

/// <summary>
///     Represents a line of tools with a search, which becomes a button if the line is too narrow for the text box.
/// </summary>
/// <remarks>
///     <para>The opened search takes the place of the other tools. It closes after Escape and after the loss of the focus.</para>
///     <para>The icon of the button has the accent color while the closed search has a text.</para>
/// </remarks>
[TemplatePart(PanelPartName, typeof(SearchStripPanel))]
[TemplatePart(SearchButtonPartName, typeof(Button))]
[PseudoClasses(SearchCollapsedPseudoClass, SearchOpenPseudoClass, HasSearchTextPseudoClass)]
internal sealed partial class SearchStrip : ContentControl
{
    private const string PanelPartName = "PART_Panel";
    private const string SearchButtonPartName = "PART_SearchButton";
    private const string SearchCollapsedPseudoClass = ":search-collapsed";
    private const string SearchOpenPseudoClass = ":search-open";
    private const string HasSearchTextPseudoClass = ":has-search-text";

    private SearchStripPanel? _panel;
    private Button? _searchButton;

    /// <summary>
    ///     Gets or sets the tools at the end of the strip, after the search.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? EndTools { get; set; }

    /// <summary>
    ///     Gets or sets the text box of the search.
    /// </summary>
    [GeneratedStyledProperty]
    public partial TextBox? SearchBox { get; set; }

    /// <summary>
    ///     Gets or sets the tip of the button that opens the search.
    /// </summary>
    [GeneratedStyledProperty]
    public partial string? SearchTip { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the search takes the place of the other tools.
    /// </summary>
    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial bool IsSearchOpen { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the closed search is a button at each width.
    /// </summary>
    [GeneratedStyledProperty]
    public partial bool IsSearchAlwaysCollapsed { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether a search with a text remains open after the loss of the focus.
    /// </summary>
    [GeneratedStyledProperty]
    public partial bool IsSearchOpenWithText { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the closed search is a button.
    /// </summary>
    public bool IsSearchCollapsed { get; private set; }

    /// <summary>
    ///     Opens the search if it is a button and moves the focus to the text box.
    /// </summary>
    public void OpenSearch()
    {
        if (IsSearchCollapsed)
        {
            SetCurrentValue(IsSearchOpenProperty, true);
        }

        SearchBox?.Focus(NavigationMethod.Directional);
    }

    /// <summary>
    ///     Changes the search to a button or to a text box.
    /// </summary>
    /// <param name="isCollapsed"><see langword="true" /> to show the button; otherwise, <see langword="false" />.</param>
    /// <remarks>A text box with the focus remains visible, because a person enters a text into it.</remarks>
    public void SetIsSearchCollapsed(bool isCollapsed)
    {
        if (isCollapsed == IsSearchCollapsed)
        {
            return;
        }

        // A hidden text box loses the focus, therefore the search opens before the change of the state
        if (isCollapsed && SearchBox is { IsKeyboardFocusWithin: true })
        {
            SetCurrentValue(IsSearchOpenProperty, true);
        }

        IsSearchCollapsed = isCollapsed;
        PseudoClasses.Set(SearchCollapsedPseudoClass, isCollapsed);

        if (!isCollapsed)
        {
            SetCurrentValue(IsSearchOpenProperty, false);
        }
    }

    /// <inheritdoc />
    protected override void OnApplyTemplate(TemplateAppliedEventArgs eventArgs)
    {
        base.OnApplyTemplate(eventArgs);

        _searchButton?.Click -= OnSearchButtonClick;

        _panel = eventArgs.NameScope.Find<SearchStripPanel>(PanelPartName);
        _searchButton = eventArgs.NameScope.Find<Button>(SearchButtonPartName);

        _searchButton?.Click += OnSearchButtonClick;
        UpdateSearchText();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SearchBoxProperty)
        {
            var (oldSearchBox, newSearchBox) = change.GetOldAndNewValue<TextBox?>();

            oldSearchBox?.LostFocus -= OnSearchBoxLostFocus;
            oldSearchBox?.PropertyChanged -= OnSearchBoxPropertyChanged;
            newSearchBox?.LostFocus += OnSearchBoxLostFocus;
            newSearchBox?.PropertyChanged += OnSearchBoxPropertyChanged;
            UpdateSearchText();
        }
        else if (change.Property == IsSearchOpenProperty)
        {
            UpdateIsSearchOpen(change.GetNewValue<bool>());
        }
        else if (change.Property == SearchTipProperty)
        {
            UpdateSearchText();
        }
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs eventArgs)
    {
        base.OnKeyDown(eventArgs);

        if (eventArgs is { Handled: false, Key: Key.Escape } && IsSearchOpen)
        {
            SetCurrentValue(IsSearchOpenProperty, false);
            _searchButton?.Focus(NavigationMethod.Directional);
            eventArgs.Handled = true;
        }
    }

    private void UpdateIsSearchOpen(bool isOpen)
    {
        PseudoClasses.Set(SearchOpenPseudoClass, isOpen);
        _panel?.InvalidateMeasure();

        if (isOpen && SearchBox is { IsKeyboardFocusWithin: false } searchBox)
        {
            searchBox.Focus();
            searchBox.CaretIndex = searchBox.Text?.Length ?? 0;
        }
    }

    private void UpdateSearchText()
    {
        var hasText = !string.IsNullOrEmpty(SearchBox?.Text);

        PseudoClasses.Set(HasSearchTextPseudoClass, hasText);
        if (_searchButton is not null)
        {
            ToolTip.SetTip(_searchButton, hasText ? $"{SearchTip}: {SearchBox!.Text}" : SearchTip);
        }
    }

    private void OnSearchButtonClick(object? sender, RoutedEventArgs eventArgs)
    {
        OpenSearch();
    }

    private void OnSearchBoxPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == TextBox.TextProperty)
        {
            UpdateSearchText();
        }
    }

    // The menu of the text box also takes the focus, and it pastes into the open search
    private void OnSearchBoxLostFocus(object? sender, FocusChangedEventArgs eventArgs)
    {
        var searchBox = SearchBox!;

        if (searchBox.ContextFlyout is { IsOpen: true } || eventArgs.NewFocusedElement is Visual visual && searchBox.IsVisualAncestorOf(visual))
        {
            return;
        }

        if (!IsSearchOpenWithText || string.IsNullOrEmpty(searchBox.Text))
        {
            SetCurrentValue(IsSearchOpenProperty, false);
        }
    }
}

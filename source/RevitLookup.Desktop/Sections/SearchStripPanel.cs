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

namespace RevitLookup.Desktop.Sections;

/// <summary>
///     Represents the layout of a <see cref="SearchStrip" />.
/// </summary>
/// <remarks>
///     <para>The template contains the tools, the button of the search, the text box of the search, and the tools at the end in this order.</para>
///     <para>The search becomes narrower together with the panel. It becomes a button below its smallest width.</para>
/// </remarks>
internal sealed class SearchStripPanel : Panel
{
    /// <summary>
    ///     The smallest width of the text box.
    /// </summary>
    /// <remarks>The longest prompt, <c>Search parameters</c>, has a width of 117. The icon before it and the padding after it have a width of 42.</remarks>
    private const double MinSearchWidth = 160;

    /// <summary>
    ///     The width of the text box in a wide panel.
    /// </summary>
    private const double MaxSearchWidth = 240;

    private const double Spacing = 8;

    private double _toolsWidth;
    private double _endToolsWidth;
    private double _searchWidth;

    private Control Tools => Children[0];

    private Control SearchButton => Children[1];

    private Control SearchBox => Children[2];

    private Control EndTools => Children[3];

    private SearchStrip Strip => (SearchStrip)TemplatedParent!;

    /// <inheritdoc />
    /// <remarks>The available width decides whether the search is a button. The same width therefore gives the same layout in a growing and in a shrinking window.</remarks>
    protected override Size MeasureOverride(Size availableSize)
    {
        // The widths of the tools are unknown while an open search hides them
        if (Tools.IsVisible)
        {
            _toolsWidth = MeasureWidth(Tools, availableSize);
            _endToolsWidth = MeasureWidth(EndTools, availableSize);
        }

        var searchWidth = availableSize.Width - AddSpacing(_toolsWidth) - AddSpacing(_endToolsWidth);
        Strip.SetIsSearchCollapsed(Strip.SearchBox is not null && (Strip.IsSearchAlwaysCollapsed || searchWidth < MinSearchWidth));

        if (Strip.IsSearchOpen)
        {
            SearchBox.Measure(availableSize);

            return SearchBox.DesiredSize;
        }

        var searchSize = MeasureSearch(availableSize, searchWidth);
        var otherWidth = AddSpacing(searchSize.Width) + AddSpacing(MeasureWidth(EndTools, availableSize));

        _searchWidth = searchSize.Width;
        Tools.Measure(availableSize.WithWidth(Math.Max(availableSize.Width - otherWidth, val2: 0)));

        return new Size(Tools.DesiredSize.Width + otherWidth, Math.Max(Math.Max(Tools.DesiredSize.Height, EndTools.DesiredSize.Height), searchSize.Height));
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Strip.IsSearchOpen)
        {
            SearchBox.Arrange(new Rect(finalSize));

            return finalSize;
        }

        var endToolsWidth = EndTools.DesiredSize.Width;
        var searchStart = finalSize.Width - AddSpacing(endToolsWidth) - _searchWidth;
        var search = Strip.IsSearchCollapsed ? SearchButton : SearchBox;

        EndTools.Arrange(new Rect(finalSize.Width - endToolsWidth, y: 0, endToolsWidth, finalSize.Height));
        search.Arrange(new Rect(searchStart, y: 0, _searchWidth, finalSize.Height));
        Tools.Arrange(new Rect(x: 0, y: 0, Math.Max(finalSize.Width - AddSpacing(endToolsWidth) - AddSpacing(_searchWidth), val2: 0), finalSize.Height));

        return finalSize;
    }

    private static double AddSpacing(double width)
    {
        return width > 0 ? width + Spacing : 0;
    }

    private static double MeasureWidth(Control tools, Size availableSize)
    {
        tools.Measure(availableSize.WithWidth(double.PositiveInfinity));

        return tools.DesiredSize.Width;
    }

    private Size MeasureSearch(Size availableSize, double searchWidth)
    {
        if (Strip.IsSearchCollapsed)
        {
            SearchButton.Measure(availableSize);

            return SearchButton.DesiredSize;
        }

        if (Strip.SearchBox is null)
        {
            return default;
        }

        var size = availableSize.WithWidth(Math.Clamp(searchWidth, MinSearchWidth, MaxSearchWidth));
        SearchBox.Measure(size);

        // The entered text doesn't change the width of the text box
        return size.WithHeight(SearchBox.DesiredSize.Height);
    }
}

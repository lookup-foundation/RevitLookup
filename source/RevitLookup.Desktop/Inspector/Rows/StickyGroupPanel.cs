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
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;
using Avalonia.VisualTree;

namespace RevitLookup.Desktop.Inspector.Rows;

/// <summary>
///     Represents the rows of a list and, above them, the header of the group of the first visible row.
/// </summary>
internal sealed partial class StickyGroupPanel : VirtualizingStackPanel
{
    private readonly ListBoxItem _header;
    private readonly Panel _headerLayer;
    private int _groupIndex;
    private double _top;

    static StickyGroupPanel()
    {
        AffectsArrange<StickyGroupPanel>(IsHeaderStickyProperty);
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="StickyGroupPanel" /> class.
    /// </summary>
    public StickyGroupPanel()
    {
        var line = new Rectangle { Height = 1, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false };
        line.Bind(Shape.FillProperty, new DynamicResourceExtension("TabularSurfaceGridLine"));

        _header = new ListBoxItem { Focusable = false };
        AutomationProperties.SetAccessibilityView(_header, AccessibilityView.Raw);

        _headerLayer = new Panel { Children = { _header, line }, IsVisible = false, ZIndex = 1 };
        _headerLayer.Bind(BackgroundProperty, new DynamicResourceExtension("IslandFillBrush"));

        EffectiveViewportChanged += OnEffectiveViewportChanged;
        AddHandler(RequestBringIntoViewEvent, OnBringIntoViewRequested);
        AddHandler(Button.ClickEvent, OnButtonClick);
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the header of the group remains at the top while its rows scroll.
    /// </summary>
    [GeneratedStyledProperty]
    public partial bool IsHeaderSticky { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the rows have groups whose header remains at the top.
    /// </summary>
    public bool HasStickyHeader => IsHeaderSticky && Items is [GroupRow, ..];

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var size = base.ArrangeOverride(finalSize);
        ArrangeHeader(finalSize.Width);

        return size;
    }

    private void ArrangeHeader(double width)
    {
        var rowIndex = FindFirstVisibleRow();
        _groupIndex = FindGroup(rowIndex);
        _headerLayer.IsVisible = HasStickyHeader && _groupIndex >= 0 && !IsBelowTop(_groupIndex);

        if (!_headerLayer.IsVisible)
        {
            return;
        }

        if (_headerLayer.Parent is null)
        {
            AddInternalChild(_headerLayer);
        }

        _header.Content = Items[_groupIndex];
        _headerLayer.Measure(new Size(width, double.PositiveInfinity));

        var height = _headerLayer.DesiredSize.Height;
        var bottom = FindNextGroupTop(rowIndex, maximum: _top + height);
        _headerLayer.Arrange(new Rect(x: 0, bottom - height, width, height));
    }

    private int FindFirstVisibleRow()
    {
        var index = FirstRealizedIndex;

        while (index < LastRealizedIndex && ContainerFromIndex(index)?.Bounds.Bottom <= _top)
        {
            index++;
        }

        return index;
    }

    private int FindGroup(int rowIndex)
    {
        var index = 0;

        while (index <= rowIndex && Items[index] is GroupRow group)
        {
            var nextIndex = index + 1 + (group.IsExpanded ? group.Count : 0);
            if (rowIndex < nextIndex)
            {
                return index;
            }

            index = nextIndex;
        }

        return -1;
    }

    private bool IsBelowTop(int index)
    {
        return ContainerFromIndex(index)?.Bounds.Top >= _top;
    }

    private double FindNextGroupTop(int rowIndex, double maximum)
    {
        for (var index = rowIndex + 1; index <= LastRealizedIndex && ContainerFromIndex(index) is { } row && row.Bounds.Top < maximum; index++)
        {
            if (Items[index] is GroupRow)
            {
                return row.Bounds.Top;
            }
        }

        return maximum;
    }

    private void OnEffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs eventArgs)
    {
        _top = eventArgs.EffectiveViewport.Top;

        InvalidateArrange();
    }

    private void OnBringIntoViewRequested(object? sender, RequestBringIntoViewEventArgs eventArgs)
    {
        if (!HasStickyHeader || eventArgs.TargetObject.FindAncestorOfType<ListBoxItem>(includeSelf: true) is not { Content: not GroupRow })
        {
            return;
        }

        var headerHeight = _headerLayer.DesiredSize.Height;
        var target = eventArgs.TargetRect;
        eventArgs.TargetRect = new Rect(target.X, target.Y - headerHeight, target.Width, target.Height + headerHeight);
    }

    private void OnButtonClick(object? sender, RoutedEventArgs eventArgs)
    {
        if (_header.IsVisualAncestorOf(eventArgs.Source as Visual))
        {
            ScrollIntoView(_groupIndex);
        }
    }
}

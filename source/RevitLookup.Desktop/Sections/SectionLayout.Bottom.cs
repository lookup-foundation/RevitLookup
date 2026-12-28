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

[TemplatePart(BottomPresenterPartName, typeof(ContentPresenter))]
[TemplatePart(BottomSplitterPartName, typeof(GridSplitter))]
[PseudoClasses(HasBottomPseudoClass)]
internal sealed partial class SectionLayout
{
    private const string BottomPresenterPartName = "PART_BottomPresenter";
    private const string BottomSplitterPartName = "PART_BottomSplitter";
    private const string HasBottomPseudoClass = ":has-bottom";

    /// <summary>
    ///     The minimum height of the islands above and below the splitter.
    /// </summary>
    /// <remarks>The smallest window has this place for both islands.</remarks>
    private const double MinIslandHeight = 170;

    /// <summary>
    ///     The gap between two islands, which the columns of the template also have.
    /// </summary>
    private const double IslandGap = 4;

    private ContentPresenter? _bottomPresenter;
    private GridSplitter? _bottomSplitter;
    private RowDefinitions? _rows;

    /// <summary>
    ///     Gets or sets the content of the island at the bottom, which has the width of the section.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? Bottom { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the island at the bottom is visible.
    /// </summary>
    [GeneratedStyledProperty]
    public partial bool IsBottomVisible { get; set; }

    /// <summary>
    ///     Gets or sets the height of the island at the bottom that a person selected.
    /// </summary>
    /// <remarks>If the window is too low for this height, the island is lower and the value is the same.</remarks>
    [GeneratedStyledProperty(DefaultValue = 288.0, DefaultBindingMode = BindingMode.TwoWay)]
    public partial double BottomHeight { get; set; }

    private bool HasBottom => Bottom is not null && IsBottomVisible;

    private void ApplyBottomTemplate(INameScope nameScope)
    {
        _bottomSplitter?.DragCompleted -= OnBottomSplitterDragCompleted;
        _bottomSplitter?.KeyUp -= OnBottomSplitterKeyUp;

        _bottomPresenter = nameScope.Find<ContentPresenter>(BottomPresenterPartName);
        _bottomSplitter = nameScope.Find<GridSplitter>(BottomSplitterPartName);
        _rows = nameScope.Find<Grid>(RootPartName)?.RowDefinitions;

        _bottomSplitter?.DragCompleted += OnBottomSplitterDragCompleted;
        _bottomSplitter?.KeyUp += OnBottomSplitterKeyUp;

        UpdateBottom();
    }

    private void UpdateBottom()
    {
        PseudoClasses.Set(HasBottomPseudoClass, HasBottom);

        if (_rows is [_, var islands, var gap, var bottom, _])
        {
            islands.MinHeight = HasBottom ? MinIslandHeight : 0;
            gap.Height = new GridLength(HasBottom ? IslandGap : 0);
            bottom.MinHeight = HasBottom ? MinIslandHeight : 0;
            bottom.Height = new GridLength(HasBottom ? BottomHeight : 0);

            LimitBottom();
        }
    }

    // The island at the bottom gives its height to the other islands when the window becomes lower
    private void LimitBottom()
    {
        if (_rows is [var header, _, _, var bottom, var footer] && Bounds.Height > 0)
        {
            bottom.MaxHeight = Math.Max(MinIslandHeight, Bounds.Height - header.ActualHeight - MinIslandHeight - IslandGap - footer.ActualHeight);
        }
    }

    private void RememberBottomHeight()
    {
        if (_rows is [_, _, _, var bottom, _])
        {
            SetCurrentValue(BottomHeightProperty, bottom.ActualHeight);
        }
    }

    private void OnBottomSplitterDragCompleted(object? sender, VectorEventArgs eventArgs)
    {
        RememberBottomHeight();
    }

    private void OnBottomSplitterKeyUp(object? sender, KeyEventArgs eventArgs)
    {
        RememberBottomHeight();
    }
}

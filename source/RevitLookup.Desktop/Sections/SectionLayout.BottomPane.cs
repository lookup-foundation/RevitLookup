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

namespace RevitLookup.Desktop.Sections;

[TemplatePart(BottomPanePresenterPartName, typeof(ContentPresenter))]
[TemplatePart(BottomPaneSplitterPartName, typeof(GridSplitter))]
[PseudoClasses(HasBottomPanePseudoClass)]
internal sealed partial class SectionLayout
{
    private const string BottomPanePresenterPartName = "PART_BottomPanePresenter";
    private const string BottomPaneSplitterPartName = "PART_BottomPaneSplitter";
    private const string HasBottomPanePseudoClass = ":has-bottom-pane";

    /// <summary>
    ///     The minimum height of the islands above and below the splitter.
    /// </summary>
    /// <remarks>The smallest window has this place for both islands.</remarks>
    private const double MinIslandHeight = 170;

    /// <summary>
    ///     The gap between two islands, which the columns of the template also have.
    /// </summary>
    private const double IslandGap = 4;

    private ContentPresenter? _bottomPanePresenter;
    private GridSplitter? _bottomPaneSplitter;
    private RowDefinitions? _rows;

    /// <summary>
    ///     Gets or sets the content of the bottom pane, which has the width of the section.
    /// </summary>
    [GeneratedStyledProperty]
    public partial object? BottomPane { get; set; }

    /// <summary>
    ///     Gets or sets the data template that renders <see cref="BottomPane" />.
    /// </summary>
    [GeneratedStyledProperty]
    public partial IDataTemplate? BottomPaneTemplate { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the bottom pane is visible.
    /// </summary>
    [GeneratedStyledProperty]
    public partial bool IsBottomPaneVisible { get; set; }

    /// <summary>
    ///     Gets or sets the height of the bottom pane that a person selected.
    /// </summary>
    /// <remarks>If the window is too low for this height, the pane is lower and the value is the same.</remarks>
    [GeneratedStyledProperty(DefaultValue = 288.0, DefaultBindingMode = BindingMode.TwoWay)]
    public partial double BottomPaneHeight { get; set; }

    private bool HasVisibleBottomPane => BottomPane is not null && IsBottomPaneVisible;

    private void ApplyBottomPaneTemplate(INameScope nameScope)
    {
        _bottomPaneSplitter?.DragCompleted -= OnBottomPaneSplitterDragCompleted;
        _bottomPaneSplitter?.KeyUp -= OnBottomPaneSplitterKeyUp;

        _bottomPanePresenter = nameScope.Find<ContentPresenter>(BottomPanePresenterPartName);
        _bottomPaneSplitter = nameScope.Find<GridSplitter>(BottomPaneSplitterPartName);
        _rows = nameScope.Find<Grid>(RootPartName)?.RowDefinitions;

        _bottomPaneSplitter?.DragCompleted += OnBottomPaneSplitterDragCompleted;
        _bottomPaneSplitter?.KeyUp += OnBottomPaneSplitterKeyUp;

        UpdateBottomPane();
    }

    private void UpdateBottomPane()
    {
        PseudoClasses.Set(HasBottomPanePseudoClass, HasVisibleBottomPane);

        if (_rows is [_, var islands, var gap, var bottom, _])
        {
            islands.MinHeight = HasVisibleBottomPane ? MinIslandHeight : 0;
            gap.Height = new GridLength(HasVisibleBottomPane ? IslandGap : 0);
            bottom.MinHeight = HasVisibleBottomPane ? MinIslandHeight : 0;
            bottom.Height = new GridLength(HasVisibleBottomPane ? BottomPaneHeight : 0);

            LimitBottomPane();
        }
    }

    // The bottom pane gives its height to the other islands when the window becomes lower
    private void LimitBottomPane()
    {
        if (_rows is [var header, _, _, var bottom, var footer] && Bounds.Height > 0)
        {
            bottom.MaxHeight = Math.Max(MinIslandHeight, Bounds.Height - header.ActualHeight - MinIslandHeight - IslandGap - footer.ActualHeight);
        }
    }

    private void RememberBottomPaneHeight()
    {
        if (_rows is [_, _, _, var bottom, _])
        {
            SetCurrentValue(BottomPaneHeightProperty, bottom.ActualHeight);
        }
    }

    private void OnBottomPaneSplitterDragCompleted(object? sender, VectorEventArgs eventArgs)
    {
        RememberBottomPaneHeight();
    }

    private void OnBottomPaneSplitterKeyUp(object? sender, KeyEventArgs eventArgs)
    {
        RememberBottomPaneHeight();
    }
}

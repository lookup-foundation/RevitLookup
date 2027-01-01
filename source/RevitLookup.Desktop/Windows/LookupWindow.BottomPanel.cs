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
using Avalonia.Controls;
using Avalonia.Input;
using RevitLookup.Desktop.BottomPanel;

namespace RevitLookup.Desktop.Windows;

internal sealed partial class LookupWindow
{
    /// <summary>
    ///     The minimum height of the panel and of the islands above it.
    /// </summary>
    /// <remarks>The smallest window has this place for both of them.</remarks>
    private const double MinIslandHeight = 170;

    /// <summary>
    ///     The minimum height of a section: the header, whose height is the resource <c>WindowBarSize</c>, and the islands.
    /// </summary>
    private const double MinSectionHeight = 48 + MinIslandHeight;

    /// <summary>
    ///     The gap between the panel and the islands above it, which the islands of a section also have.
    /// </summary>
    private const double IslandGap = 4;

    private void ShowPanel(BottomPanelViewModel panel)
    {
        if (SectionArea.RowDefinitions is [var section, var gap, var bottom])
        {
            section.MinHeight = panel.IsOpen ? MinSectionHeight : 0;
            gap.Height = new GridLength(panel.IsOpen ? IslandGap : 0);
            bottom.MinHeight = panel.IsOpen ? MinIslandHeight : 0;
            bottom.Height = new GridLength(panel.IsOpen ? panel.Height : 0);

            LimitPanelHeight();
        }
    }

    private void LimitPanelHeight()
    {
        if (SectionArea.Bounds.Height > 0)
        {
            SectionArea.RowDefinitions[2].MaxHeight = Math.Max(MinIslandHeight, SectionArea.Bounds.Height - MinSectionHeight - IslandGap);
        }
    }

    private void RememberPanelHeight()
    {
        _viewModel!.BottomPanel.Height = SectionArea.RowDefinitions[2].ActualHeight;
    }

    private void OnBottomPanelPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(BottomPanelViewModel.IsOpen) or nameof(BottomPanelViewModel.Height))
        {
            ShowPanel(_viewModel!.BottomPanel);
        }
    }

    [UsedImplicitly(Reason = "LookupWindow.axaml")]
    private void OnSectionAreaSizeChanged(object? sender, SizeChangedEventArgs eventArgs)
    {
        LimitPanelHeight();
    }

    [UsedImplicitly(Reason = "LookupWindow.axaml")]
    private void OnPanelSplitterDragCompleted(object? sender, VectorEventArgs eventArgs)
    {
        RememberPanelHeight();
    }

    [UsedImplicitly(Reason = "LookupWindow.axaml")]
    private void OnPanelSplitterKeyUp(object? sender, KeyEventArgs eventArgs)
    {
        RememberPanelHeight();
    }
}

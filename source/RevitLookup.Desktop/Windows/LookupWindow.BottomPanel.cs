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
using RevitLookup.Desktop.Sections;

namespace RevitLookup.Desktop.Windows;

internal sealed partial class LookupWindow
{
    private const double MinSectionHeight = SectionLayout.HeaderHeight + SectionLayout.MinIslandSize;

    private void ShowPanel(BottomPanelViewModel panel)
    {
        if (SectionArea.RowDefinitions is [var section, var gap, var bottom])
        {
            section.MinHeight = panel.IsOpen ? MinSectionHeight : 0;
            gap.Height = panel.IsOpen ? SectionLayout.IslandGap : new GridLength(0);
            bottom.MinHeight = panel.IsOpen ? SectionLayout.MinIslandSize : 0;
            bottom.Height = new GridLength(panel.IsOpen ? panel.Height : 0);

            UpdatePanelMaxHeight();
        }
    }

    private void UpdatePanelMaxHeight()
    {
        if (SectionArea.Bounds.Height > 0)
        {
            SectionArea.RowDefinitions[2].MaxHeight = Math.Max(SectionLayout.MinIslandSize, SectionArea.Bounds.Height - MinSectionHeight - SectionLayout.IslandGap.Value);
        }
    }

    private void SavePanelHeight()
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
        UpdatePanelMaxHeight();
    }

    [UsedImplicitly(Reason = "LookupWindow.axaml")]
    private void OnPanelSplitterDragCompleted(object? sender, VectorEventArgs eventArgs)
    {
        SavePanelHeight();
    }

    [UsedImplicitly(Reason = "LookupWindow.axaml")]
    private void OnPanelSplitterKeyUp(object? sender, KeyEventArgs eventArgs)
    {
        SavePanelHeight();
    }
}

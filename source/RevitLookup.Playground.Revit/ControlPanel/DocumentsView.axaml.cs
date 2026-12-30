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

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the tab with the documents in Revit.
/// </summary>
internal sealed partial class DocumentsView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="DocumentsView" /> class.
    /// </summary>
    public DocumentsView()
    {
        InitializeComponent();
    }

    // The button disappears together with the project, and the focus remains on the tile
    private void OnCloseButtonClick(object? sender, RoutedEventArgs eventArgs)
    {
        ((Button)sender!).GetVisualParent()!.GetVisualChildren().OfType<Button>().First().Focus();
    }
}

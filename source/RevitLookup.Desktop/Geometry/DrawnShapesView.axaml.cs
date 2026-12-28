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

namespace RevitLookup.Desktop.Geometry;

/// <summary>
///     Represents the button with the number of the shapes in Revit and their list.
/// </summary>
internal sealed partial class DrawnShapesView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="DrawnShapesView" /> class.
    /// </summary>
    public DrawnShapesView()
    {
        InitializeComponent();

        ShapesButton.PropertyChanged += OnShapesButtonPropertyChanged;
    }

    // A flyout remains open without the button that it belongs to
    private void OnShapesButtonPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.Property == IsVisibleProperty && !ShapesButton.IsVisible)
        {
            ShapesButton.Flyout?.Hide();
        }
    }
}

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

namespace RevitLookup.Desktop.Geometry;

/// <summary>
///     Represents the view of a geometry with the command that draws it in Revit.
/// </summary>
internal sealed partial class GeometryPreview : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="GeometryPreview" /> class.
    /// </summary>
    public GeometryPreview()
    {
        InitializeComponent();
    }

    // A change of the first set is visible in the model
    private void OnOptionsOpening(object? sender, EventArgs eventArgs)
    {
        ((GeometryPreviewViewModel)DataContext!).Options.Choice.Reset();
    }
}

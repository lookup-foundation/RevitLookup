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

namespace RevitLookup.Desktop.Model;

/// <summary>
///     Represents the view of the section Model.
/// </summary>
internal sealed partial class ModelView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ModelView" /> class.
    /// </summary>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public ModelView()
    {
        InitializeComponent();
        Layout.SearchBox = InspectorTools.SearchBox;
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ModelView" /> class.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    public ModelView(ModelViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }
}

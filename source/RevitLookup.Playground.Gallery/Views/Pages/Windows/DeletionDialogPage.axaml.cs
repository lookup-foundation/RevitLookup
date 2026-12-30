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
using RevitLookup.Playground.Gallery.ViewModels.Pages.Windows;

namespace RevitLookup.Playground.Gallery.Views.Pages.Windows;

/// <summary>
///     Represents the page of <see cref="RevitLookup.Desktop.Deletion.DeletionDialog" />.
/// </summary>
internal sealed partial class DeletionDialogPage : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="DeletionDialogPage" /> class.
    /// </summary>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public DeletionDialogPage()
    {
        InitializeComponent();
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="DeletionDialogPage" /> class with a view model.
    /// </summary>
    /// <param name="viewModel">The options of the examples.</param>
    public DeletionDialogPage(DeletionDialogPageViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }
}

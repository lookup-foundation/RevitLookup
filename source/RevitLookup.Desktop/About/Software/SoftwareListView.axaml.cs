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
using LookupFoundation.UI.Avalonia.Controls;

namespace RevitLookup.Desktop.About.Software;

/// <summary>
///     Represents the table with the third-party software and its licenses.
/// </summary>
internal sealed partial class SoftwareListView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="SoftwareListView" /> class.
    /// </summary>
    public SoftwareListView()
    {
        InitializeComponent();
        DataContext = new SoftwareListViewModel();
    }

    /// <summary>
    ///     Creates the dialog with the table.
    /// </summary>
    /// <returns>The dialog.</returns>
    public static ContentDialog CreateDialog()
    {
        return new ContentDialog
        {
            Title = "Third-party software",
            Content = new SoftwareListView(),
            CloseButtonText = "Close",
            DialogMaxWidth = 600
        };
    }
}

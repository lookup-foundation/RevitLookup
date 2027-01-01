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

using LookupFoundation.UI.Avalonia.Controls;

namespace RevitLookup.Desktop.Sections.About.Software;

/// <summary>
///     Shows the third-party software in a dialog over the content of the window.
/// </summary>
/// <param name="viewModel">The third-party software and its licenses.</param>
/// <param name="dialogService">The service that shows the dialog.</param>
internal sealed class SoftwareListDialog(SoftwareListViewModel viewModel, IContentDialogService dialogService)
{
    /// <summary>
    ///     Shows the dialog.
    /// </summary>
    /// <returns>A task that completes when the dialog closes.</returns>
    public Task ShowAsync()
    {
        return dialogService.ShowAsync(new ContentDialog
        {
            Title = "Third-party software",
            Content = new SoftwareListView { DataContext = viewModel },
            CloseButtonText = "Close",
            DialogMaxWidth = 600
        });
    }
}

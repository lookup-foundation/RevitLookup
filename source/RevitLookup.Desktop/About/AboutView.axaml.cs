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
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.About.Software;
using RevitLookup.Desktop.Menus;

namespace RevitLookup.Desktop.About;

/// <summary>
///     Represents the view of the section with the version, the update, and the notes of the releases.
/// </summary>
internal sealed partial class AboutView : UserControl
{
    private readonly IContentDialogService? _dialogService;

    /// <summary>
    ///     Initializes a new instance of the <see cref="AboutView" /> class.
    /// </summary>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public AboutView()
    {
        InitializeComponent();
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="AboutView" /> class.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    /// <param name="dialogService">The dialogs of the window.</param>
    public AboutView(AboutViewModel viewModel, IContentDialogService dialogService) : this()
    {
        // The window creates the view when a person opens the section
        viewModel.ExpandLatestRelease();
        DataContext = viewModel;
        _dialogService = dialogService;
    }

    private void OnCopyClick(object? sender, RoutedEventArgs eventArgs)
    {
        _ = this.CopyAsync(((AboutViewModel)DataContext!).Report);
    }

    private void OnLinkClick(object? sender, RoutedEventArgs eventArgs)
    {
        this.OpenPage(((AboutLink)((Control)sender!).DataContext!).Address);
    }

    private void OnSoftwareClick(object? sender, RoutedEventArgs eventArgs)
    {
        _ = _dialogService!.ShowAsync(new ContentDialog
        {
            Title = "Third-party software",
            Content = new SoftwareListView(),
            CloseButtonText = "Close",
            DialogMaxWidth = 600
        });
    }
}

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
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Desktop.Objects.Menus;
using RevitLookup.Desktop.Sections.About.Software;

namespace RevitLookup.Desktop.Sections.About;

/// <summary>
///     Represents the view of the section with the version, the update, and the notes of the releases.
/// </summary>
internal sealed partial class AboutView : UserControl
{
    private readonly SoftwareListDialog? _softwareDialog;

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
    /// <param name="softwareDialog">The dialog with the third-party software.</param>
    public AboutView(AboutViewModel viewModel, SoftwareListDialog softwareDialog) : this()
    {
        DataContext = viewModel;
        _softwareDialog = softwareDialog;
    }

    private bool CanShowNextRelease()
    {
        return DataContext is AboutViewModel { HasNextRelease: true };
    }

    [RelayCommand(CanExecute = nameof(CanShowNextRelease))]
    private async Task ShowNextReleaseAsync()
    {
        await Dispatcher.Yield(DispatcherPriority.Background);
        ((AboutViewModel)DataContext!).ShowNextRelease();
    }

    private void OnReleasePrepared(object? sender, ContainerPreparedEventArgs eventArgs)
    {
        NotesView.RegisterAnchorCandidate(eventArgs.Container);
    }

    private void OnReleaseClearing(object? sender, ContainerClearingEventArgs eventArgs)
    {
        NotesView.UnregisterAnchorCandidate(eventArgs.Container);
    }

    private void OnReleaseSkeletonSizeChanged(object? sender, SizeChangedEventArgs eventArgs)
    {
        if (ReleaseSkeleton.ContainerFromIndex(0) is not { Bounds.Height: > 0 and var releaseHeight })
        {
            return;
        }

        for (var index = ReleaseSkeleton.ItemCount; index * releaseHeight < eventArgs.NewSize.Height; index++)
        {
            ReleaseSkeleton.Items.Add(index);
        }
    }

    private void OnCopyClick(object? sender, RoutedEventArgs eventArgs)
    {
        _ = this.CopyAsync(((AboutViewModel)DataContext!).Report);
    }

    private void OnLinkClick(object? sender, RoutedEventArgs eventArgs)
    {
        this.OpenPage(((AboutLink)((Control)sender!).DataContext!).Address);
    }

    private void OnLogClick(object? sender, RoutedEventArgs eventArgs)
    {
        _ = TopLevel.GetTopLevel(this)!.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(((AboutViewModel)DataContext!).LogPath));
    }

    private void OnSoftwareClick(object? sender, RoutedEventArgs eventArgs)
    {
        _ = _softwareDialog!.ShowAsync();
    }
}

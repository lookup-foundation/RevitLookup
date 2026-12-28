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
using LookupFoundation.UI.Avalonia.Navigation;

namespace RevitLookup.Desktop.Settings;

/// <summary>
///     Represents the view of the section Settings.
/// </summary>
internal sealed partial class SettingsView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="SettingsView" /> class.
    /// </summary>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public SettingsView()
    {
        InitializeComponent();
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SettingsView" /> class.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    public SettingsView(SettingsViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }

    private void OnPathItemClicked(object? sender, BreadcrumbBarItemClickedEventArgs eventArgs)
    {
        ((SettingsViewModel)DataContext!).SelectedPage = (SettingsPageViewModel)eventArgs.Item!;
    }

    // The list always shows the open page
    private void OnPageCollapsed(object? sender, RoutedEventArgs eventArgs)
    {
        if (eventArgs.Source is TreeViewItem { DataContext: SettingsPageViewModel page } && DataContext is SettingsViewModel viewModel && page.Children.Contains(viewModel.SelectedPage))
        {
            viewModel.SelectedPage = page;
        }
    }
}

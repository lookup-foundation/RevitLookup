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
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Menus;

namespace RevitLookup.Desktop.Modules;

/// <summary>
///     Represents the view of the section with the loaded assemblies.
/// </summary>
/// <remarks>Revit loads assemblies during its work. The view reads them when it becomes visible and when the window becomes active.</remarks>
internal sealed partial class ModulesView : UserControl
{
    /// <summary>
    ///     The smallest width of the table that fits the median name and the median file name of the 397 assemblies in Revit 2027.
    /// </summary>
    private const double WidthWithPath = 760;

    private Window? _window;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ModulesView" /> class.
    /// </summary>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public ModulesView()
    {
        InitializeComponent();
        SelectedTextCopy.Attach(this);
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="ModulesView" /> class.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    public ModulesView(ModulesViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }

    private ModulesViewModel ViewModel => (ModulesViewModel)DataContext!;

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs eventArgs)
    {
        base.OnAttachedToVisualTree(eventArgs);

        _window = TopLevel.GetTopLevel(this) as Window;
        _window?.Activated += OnWindowActivated;
        Refresh();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs eventArgs)
    {
        _window?.Activated -= OnWindowActivated;
        _window = null;

        base.OnDetachedFromVisualTree(eventArgs);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsVisibleProperty)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        if (_window is not null && IsVisible)
        {
            ViewModel.RefreshCommand.Execute(null);
        }
    }

    private void OnWindowActivated(object? sender, EventArgs eventArgs)
    {
        Refresh();
    }

    // The panel of details shows the path if the table is narrow
    private void OnTableSizeChanged(object? sender, SizeChangedEventArgs eventArgs)
    {
        Table.Columns[^1].IsVisible = eventArgs.NewSize.Width >= WidthWithPath;
    }

    private void OnCopyClick(object? sender, RoutedEventArgs eventArgs)
    {
        var row = (ModuleRow)((Button)sender!).DataContext!;
        ViewModel.Show(row);
        Table.ScrollIntoView(row, column: null);
    }

    private void OnCopyNameOfLoadContextClick(object? sender, RoutedEventArgs eventArgs)
    {
        _ = this.CopyAsync(((sender as Control)?.DataContext as ModuleRow)?.Module.LoadContext);
    }

    private async void OnOpenFolderClick(object? sender, RoutedEventArgs eventArgs)
    {
        if (ViewModel.SelectedRow?.Module.Path is { } path)
        {
            await _window!.Launcher.LaunchDirectoryInfoAsync(new FileInfo(path).Directory!);
        }
    }

    private async void OnCopyNameClick(object? sender, RoutedEventArgs eventArgs)
    {
        await CopyAsync(static row => row.Module.Name);
    }

    private async void OnCopyFullNameClick(object? sender, RoutedEventArgs eventArgs)
    {
        await CopyAsync(static row => row.Module.FullName);
    }

    private async void OnCopyVersionClick(object? sender, RoutedEventArgs eventArgs)
    {
        await CopyAsync(static row => row.Module.Version);
    }

    private async void OnCopyLoadContextClick(object? sender, RoutedEventArgs eventArgs)
    {
        await CopyAsync(static row => row.Module.LoadContext);
    }

    private async void OnCopyPathClick(object? sender, RoutedEventArgs eventArgs)
    {
        await CopyAsync(static row => row.Module.Path);
    }

    private Task CopyAsync(Func<ModuleRow, string?> select)
    {
        var lines = Table.SelectedItems.OfType<ModuleRow>().OrderBy(static row => row.Order).Select(select);

        return _window!.Clipboard!.SetTextAsync(string.Join(Environment.NewLine, lines));
    }
}

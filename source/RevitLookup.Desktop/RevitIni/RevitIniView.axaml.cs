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
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace RevitLookup.Desktop.RevitIni;

/// <summary>
///     Represents the view of the section Revit.ini.
/// </summary>
/// <remarks>Other programs change the file during the session. The view reads it when it becomes visible and when the window becomes active.</remarks>
internal sealed partial class RevitIniView : UserControl
{
    private Window? _window;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitIniView" /> class.
    /// </summary>
    [UsedImplicitly(Reason = "Avalonia previewer")]
    public RevitIniView()
    {
        InitializeComponent();
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitIniView" /> class.
    /// </summary>
    /// <param name="viewModel">The view model.</param>
    public RevitIniView(RevitIniViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }

    private RevitIniViewModel ViewModel => (RevitIniViewModel)DataContext!;

    private EntryRow[] SelectedRows => [..ViewModel.Rows.Where(Table.SelectedItems.Contains)];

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

    private void OnNewEntryClick(object? sender, RoutedEventArgs eventArgs)
    {
        ViewModel.OpenForm(row: null);
    }

    private void OnEditClick(object? sender, RoutedEventArgs eventArgs)
    {
        ViewModel.OpenForm(ViewModel.SelectedRow);
        NewEntryButton.Flyout!.ShowAt(NewEntryButton);
    }

    private void OnSaveClick(object? sender, RoutedEventArgs eventArgs)
    {
        SaveForm();
    }

    // A popup that Avalonia draws inside the window routes no key to a default button
    private void OnFormKeyDown(object? sender, KeyEventArgs eventArgs)
    {
        if (eventArgs.Key is Key.Enter && ViewModel.Form!.CanSave)
        {
            eventArgs.Handled = true;
            SaveForm();
        }
    }

    private void SaveForm()
    {
        if (ViewModel.TrySaveForm())
        {
            NewEntryButton.Flyout!.Hide();
            Table.ScrollIntoView(ViewModel.SelectedRow, column: null);
        }
    }

    private async void OnOpenFileClick(object? sender, RoutedEventArgs eventArgs)
    {
        await _window!.Launcher.LaunchFileInfoAsync(new FileInfo(ViewModel.FilePath));
    }

    private async void OnCopyPathClick(object? sender, RoutedEventArgs eventArgs)
    {
        await _window!.Clipboard!.SetTextAsync(ViewModel.FilePath);
    }

    private async void OnHelpClick(object? sender, RoutedEventArgs eventArgs)
    {
        await _window!.Launcher.LaunchUriAsync(ViewModel.HelpAddress);
    }

    private void OnEnabledClick(object? sender, RoutedEventArgs eventArgs)
    {
        var checkBox = (CheckBox)sender!;
        var row = GetRow(sender);
        ViewModel.SetIsEnabled([row], checkBox.IsChecked is true);

        // After a failed change the file has the previous state
        checkBox.SetCurrentValue(CheckBox.IsCheckedProperty, row.State.IsEnabled);
    }

    private void OnValueEditStarting(object? sender, DataGridPreparingCellForEditEventArgs eventArgs)
    {
        ((TextBox)eventArgs.EditingElement).SelectAll();
    }

    private void OnValueEditEnding(object? sender, DataGridCellEditEndingEventArgs eventArgs)
    {
        if (eventArgs.EditAction is not DataGridEditAction.Commit)
        {
            return;
        }

        var row = (EntryRow)eventArgs.Row.DataContext!;
        var value = ((TextBox)eventArgs.EditingElement).Text ?? string.Empty;

        // The change can add rows of another program, which the table accepts only after the end of the edit
        Dispatcher.UIThread.Post(() => ViewModel.SetValue(row, value));
    }

    private void OnRevertClick(object? sender, RoutedEventArgs eventArgs)
    {
        ViewModel.RevertToDefault([GetRow(sender)]);
    }

    private void OnDeleteClick(object? sender, RoutedEventArgs eventArgs)
    {
        ViewModel.Delete([GetRow(sender)]);
    }

    private async void OnCopyNamesClick(object? sender, RoutedEventArgs eventArgs)
    {
        await CopyAsync(static state => state.Key.Name);
    }

    private async void OnCopyValuesClick(object? sender, RoutedEventArgs eventArgs)
    {
        await CopyAsync(static state => state.Value);
    }

    private async void OnCopyLinesClick(object? sender, RoutedEventArgs eventArgs)
    {
        await CopyAsync(static state => $"{state.Key.Name}={state.Value}");
    }

    private void OnRevertSelectedClick(object? sender, RoutedEventArgs eventArgs)
    {
        ViewModel.RevertToDefault(SelectedRows);
    }

    private void OnEnableSelectedClick(object? sender, RoutedEventArgs eventArgs)
    {
        ViewModel.SetIsEnabled(SelectedRows, isEnabled: true);
    }

    private void OnDisableSelectedClick(object? sender, RoutedEventArgs eventArgs)
    {
        ViewModel.SetIsEnabled(SelectedRows, isEnabled: false);
    }

    private void OnDeleteSelectedClick(object? sender, RoutedEventArgs eventArgs)
    {
        ViewModel.Delete(SelectedRows);
    }

    private void OnTextToolTipOpening(object? sender, CancelRoutedEventArgs eventArgs)
    {
        eventArgs.Cancel = !((TextBlock)sender!).TextLayout.TextLines.Any(static line => line.HasCollapsed);
    }

    private Task CopyAsync(Func<SettingState, string> select)
    {
        return _window!.Clipboard!.SetTextAsync(string.Join(Environment.NewLine, SelectedRows.Select(row => select(row.State))));
    }

    private static EntryRow GetRow(object? sender)
    {
        return (EntryRow)((Control)sender!).DataContext!;
    }
}

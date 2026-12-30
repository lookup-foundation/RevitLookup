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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows.Placement;

namespace RevitLookup.Desktop.Windows;

/// <summary>
///     Opens the main window by the requests of Revit and the new windows by the requests of a person.
/// </summary>
/// <param name="scopeFactory">The factory of the service scope of each window.</param>
/// <param name="session">The session with the requests of Revit.</param>
/// <param name="settings">The settings with the choice to place the windows in front of Revit.</param>
/// <param name="appearance">The theme and the accent color of the windows.</param>
/// <param name="placer">The places of the windows.</param>
/// <param name="revitWindow">The main window of Revit.</param>
/// <param name="logger">The logger of the windows.</param>
/// <remarks>
///     <para>The user interface thread calls the service.</para>
///     <para>The close of the main window hides it, and the next request shows it with the same content.</para>
/// </remarks>
internal sealed partial class WindowService(
    IServiceScopeFactory scopeFactory,
    RevitSession session,
    SettingsFile<GeneralSettings> settings,
    ApplicationAppearance appearance,
    WindowPlacer placer,
    IRevitWindow revitWindow,
    ILogger<WindowService> logger) : IWindowService
{
    private readonly List<OpenWindow> _windows = [];
    private OpenWindow? _mainWindow;

    /// <summary>
    ///     Prepares the main window and shows it at each request of Revit.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation, which completes together with the application.</returns>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        appearance.Attach(Application.Current!);
        settings.Changed += OnSettingsChanged;

        try
        {
            _mainWindow = CreateMainWindow();

            await foreach (var request in session.WindowRequests.ReadAllAsync(cancellationToken))
            {
                ShowMainWindow(_mainWindow, request);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    /// <inheritdoc />
    public void OpenNewWindow(MainViewModel source)
    {
        OpenNewWindow(source, viewModel => viewModel.CopyFrom(source));
    }

    /// <inheritdoc />
    public void OpenNewWindow<TSection>(TSection source, Action<TSection> open) where TSection : SectionViewModel
    {
        var sourceViewModel = _windows.Single(window => window.ViewModel.GetSection(source.Section) == source).ViewModel;

        OpenNewWindow(sourceViewModel, viewModel =>
        {
            viewModel.Section = source.Section;
            open((TSection)viewModel.GetSection(source.Section));
        });
    }

    private void OpenNewWindow(MainViewModel source, Action<MainViewModel> open)
    {
        var sourceWindow = _windows.Single(window => window.ViewModel == source).Window;
        var openWindow = CreateWindow();
        open(openWindow.ViewModel);

        var window = openWindow.Window;
        window.Closed += (_, _) => Close(openWindow);

        placer.PlaceBeside(window, sourceWindow);
        window.Show();
        PlaceAboveRevit(openWindow);
    }

    private OpenWindow CreateMainWindow()
    {
        var mainWindow = CreateWindow();
        placer.Attach(mainWindow.Window);
        mainWindow.Window.Closing += OnMainWindowClosing;

        return mainWindow;
    }

    private OpenWindow CreateWindow()
    {
        var scope = scopeFactory.CreateScope();
        var openWindow = new OpenWindow(scope.ServiceProvider.GetRequiredService<MainWindow>(), scope.ServiceProvider.GetRequiredService<MainViewModel>(), scope);
        _windows.Add(openWindow);

        return openWindow;
    }

    private void ShowMainWindow(OpenWindow mainWindow, WindowRequest request)
    {
        mainWindow.ViewModel.Open(request);

        if (!mainWindow.Window.IsVisible)
        {
            placer.Place(mainWindow.Window);
            mainWindow.Window.Show();
            PlaceAboveRevit(mainWindow);
        }

        BringToFront(mainWindow.Window);
        LogWindowShown(logger, request.ObjectIds.Count);
    }

    // Windows activates a window only for the active process, and a topmost window is in front without an activation
    private static void BringToFront(Window window)
    {
        if (window.WindowState is WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Topmost = true;
        window.Activate();
        window.Topmost = false;
    }

    private void OnMainWindowClosing(object? sender, WindowClosingEventArgs eventArgs)
    {
        if (_mainWindow is null)
        {
            return;
        }

        if (_mainWindow.Window.IsVisible)
        {
            placer.Save(_mainWindow.Window);
        }

        if (eventArgs.CloseReason is WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown)
        {
            return;
        }

        eventArgs.Cancel = true;
        _mainWindow.StopPlacementAboveRevit();
        _mainWindow.Window.Hide();
        _mainWindow.ViewModel.OnClosed();
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        foreach (var openWindow in _windows)
        {
            openWindow.StopPlacementAboveRevit();
            PlaceAboveRevit(openWindow);
        }
    }

    private void PlaceAboveRevit(OpenWindow openWindow)
    {
        if (settings.Current.IsAboveRevit && openWindow.Window.IsVisible)
        {
            openWindow.PlacementAboveRevit = revitWindow.PlaceAbove(openWindow.Window);
        }
    }

    private void Close(OpenWindow openWindow)
    {
        _windows.Remove(openWindow);
        openWindow.StopPlacementAboveRevit();
        openWindow.Scope.Dispose();
    }

    [LoggerMessage(LogLevel.Information, "The main window is open for {ObjectCount} objects")]
    private static partial void LogWindowShown(ILogger logger, int objectCount);

    /// <summary>
    ///     Represents a window with its service scope.
    /// </summary>
    /// <param name="Window">The window.</param>
    /// <param name="ViewModel">The view model of the window.</param>
    /// <param name="Scope">The scope with the views and the view models of the sections.</param>
    private sealed record OpenWindow(MainWindow Window, MainViewModel ViewModel, IServiceScope Scope)
    {
        /// <summary>
        ///     Gets or sets the object that places the window in front of Revit, or <see langword="null" /> if the settings or the system exclude it.
        /// </summary>
        public IDisposable? PlacementAboveRevit { get; set; }

        /// <summary>
        ///     Ends the placement in front of Revit.
        /// </summary>
        public void StopPlacementAboveRevit()
        {
            PlacementAboveRevit?.Dispose();
            PlacementAboveRevit = null;
        }
    }
}

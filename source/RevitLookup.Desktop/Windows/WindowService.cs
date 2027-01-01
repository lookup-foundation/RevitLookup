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

using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Windows.Placement;

namespace RevitLookup.Desktop.Windows;

/// <summary>
///     Opens the windows of the documents by the requests of Revit and the pinned windows by the requests of a person.
/// </summary>
/// <param name="scopeFactory">The factory of the service scope of each window.</param>
/// <param name="session">The session with the requests and the documents of Revit.</param>
/// <param name="settings">The settings with the choice to place the windows in front of Revit.</param>
/// <param name="appearance">The theme and the accent color of the windows.</param>
/// <param name="placementService">The service that places the windows.</param>
/// <param name="revitMainWindow">The main window of Revit.</param>
/// <param name="logger">The logger of the windows.</param>
/// <remarks>
///     <para>The user interface thread calls the service.</para>
///     <para>Each document has at most one window that isn't pinned. If a person closes this window, it is hidden, and the next request for the document shows it with the same content. Only the window that was closed last is hidden.</para>
///     <para>A pinned window contains what a person opened from another window. No request of Revit changes it.</para>
///     <para>The service closes every window when it stops. The host stops it before the connection to Revit.</para>
/// </remarks>
internal sealed partial class WindowService(
    IServiceScopeFactory scopeFactory,
    RevitSession session,
    SettingsFile<GeneralSettings> settings,
    ApplicationAppearance appearance,
    WindowPlacementService placementService,
    IRevitMainWindow revitMainWindow,
    ILogger<WindowService> logger) : BackgroundService, IWindowService
{
    /// <summary>
    ///     The windows from the one that was active last.
    /// </summary>
    private readonly List<WindowEntry> _windows = [];

    private bool _isShuttingDown;

    /// <inheritdoc />
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        settings.Changed += OnSettingsChanged;
        session.StateChanged += OnSessionStateChanged;

        return base.StartAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);

        settings.Changed -= OnSettingsChanged;
        session.StateChanged -= OnSessionStateChanged;
    }

    /// <inheritdoc />
    public void OpenWindow(LookupWindowViewModel source)
    {
        OpenWindow(source, viewModel => viewModel.CopyFrom(source));
    }

    /// <inheritdoc />
    public void OpenWindow<TSection>(TSection source, Action<TSection> open) where TSection : SectionViewModel
    {
        var sourceViewModel = _windows.Single(window => window.ViewModel.GetSection(source.Section) == source).ViewModel;

        OpenWindow(sourceViewModel, viewModel =>
        {
            viewModel.Section = source.Section;
            open((TSection)viewModel.GetSection(source.Section));
        });
    }

    /// <inheritdoc />
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Dispatcher.UIThread.InvokeAsync(() => ShowWindowsAsync(stoppingToken));
    }

    /// <summary>
    ///     Prepares the first window and shows a window at each request of Revit.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation, which completes after the last window closes.</returns>
    private async Task ShowWindowsAsync(CancellationToken cancellationToken)
    {
        appearance.Attach(Application.Current!);
        CreateWindow();

        try
        {
            await foreach (var request in session.WindowRequests.ReadAllAsync(cancellationToken))
            {
                Show(request);
            }
        }
        finally
        {
            CloseWindows();
        }
    }

    private void OpenWindow(LookupWindowViewModel source, Action<LookupWindowViewModel> open)
    {
        var sourceWindow = _windows.Single(window => window.ViewModel == source);
        var entry = CreateWindow();
        entry.ViewModel.Document.Id = sourceWindow.ViewModel.Document.Id;
        entry.ViewModel.Pin();
        entry.ViewModel.PropertyChanged += OnPinnedViewModelPropertyChanged;
        open(entry.ViewModel);

        Open(entry, sourceWindow);
    }

    private WindowEntry CreateWindow()
    {
        var scope = scopeFactory.CreateScope();
        var entry = new WindowEntry(scope.ServiceProvider.GetRequiredService<LookupWindow>(), scope.ServiceProvider.GetRequiredService<LookupWindowViewModel>(), scope);
        var window = entry.Window;

        placementService.Attach(window);
        window.Activated += (_, _) => MoveToStart(entry);
        window.Closing += (_, eventArgs) => OnWindowClosing(entry, eventArgs);
        window.Closed += (_, _) => Release(entry);
        _windows.Add(entry);

        return entry;
    }

    private void Show(WindowRequest request)
    {
        var documentId = request.DocumentId is { } requestedId && !session.IsClosed(requestedId) ? requestedId : null;
        var entry = FindWindow(documentId, hasObjects: request.ObjectIds.Count > 0) ?? CreateWindow();
        entry.ViewModel.Document.Id ??= documentId;
        entry.ViewModel.Open(request);

        if (!entry.Window.IsVisible)
        {
            Open(entry, _windows.Find(static window => window.Window is { IsVisible: true, WindowState: not WindowState.Minimized }));
        }

        BringToFront(entry.Window);
        MoveToStart(entry);
        AssignActiveDocument();
        LogWindowShown(logger, request.ObjectIds.Count);
    }

    /// <summary>
    ///     Finds the window for a request.
    /// </summary>
    /// <param name="documentId">The identifier of the document, or <see langword="null" /> for a request without an open document.</param>
    /// <param name="hasObjects"><see langword="true" /> if the request replaces the content of the window; otherwise, <see langword="false" />.</param>
    /// <returns>The window, or <see langword="null" /> if the request requires a new one.</returns>
    private WindowEntry? FindWindow(string? documentId, bool hasObjects)
    {
        if (documentId is null && !hasObjects && _windows.Find(static window => window.Window.IsVisible) is { } visibleWindow)
        {
            return visibleWindow;
        }

        var windows = _windows.Where(static window => !window.ViewModel.IsPinned).OrderByDescending(static window => window.Window.IsVisible).ToArray();

        return Array.Find(windows, window => window.ViewModel.Document.Id == documentId && !window.IsNew) ?? Array.Find(windows, static window => window.ViewModel.Document.Id is null && (window.Window.IsVisible || window.IsNew));
    }

    private void Open(WindowEntry entry, WindowEntry? neighbor)
    {
        if (neighbor is null)
        {
            placementService.Place(entry.Window);
        }
        else
        {
            placementService.PlaceBeside(entry.Window, neighbor.Window);
        }

        entry.IsNew = false;
        entry.Window.Show();
        PlaceAboveRevit(entry);
    }

    // Windows activates a window only for the active process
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

    /// <summary>
    ///     Separates the windows from the closed documents.
    /// </summary>
    private void UpdateDocuments()
    {
        foreach (var entry in _windows.ToArray())
        {
            if (entry.ViewModel.Document.Id is not { } documentId || !session.IsClosed(documentId))
            {
                continue;
            }

            if (entry.Window.IsVisible)
            {
                entry.ViewModel.Document.Id = null;
            }
            else
            {
                Close(entry);
            }
        }

        AssignActiveDocument();
    }

    /// <summary>
    ///     Assigns the active document to the visible windows without a document.
    /// </summary>
    /// <remarks>A pinned window receives it only while it follows the selection.</remarks>
    private void AssignActiveDocument()
    {
        if (session.State.Documents.FirstOrDefault(static document => document.IsActive) is not { Id: var documentId })
        {
            return;
        }

        foreach (var pinnedWindow in _windows.Where(static window => window.ViewModel is { IsPinned: true, IsFollowing: true, Document.Id: null }))
        {
            pinnedWindow.ViewModel.Document.Id = documentId;
        }

        var windows = _windows.Where(static window => !window.ViewModel.IsPinned).ToArray();

        if (Array.Exists(windows, window => window.Window.IsVisible && window.ViewModel.Document.Id == documentId) || Array.Find(windows, static window => window.Window.IsVisible && window.ViewModel.Document.Id is null) is not { } entry)
        {
            return;
        }

        if (Array.Find(windows, window => window.ViewModel.Document.Id == documentId) is { } hiddenWindow)
        {
            Close(hiddenWindow);
        }

        entry.ViewModel.Document.Id = documentId;
    }

    private void MoveToStart(WindowEntry entry)
    {
        if (_windows.Remove(entry))
        {
            _windows.Insert(0, entry);
        }
    }

    private void OnWindowClosing(WindowEntry entry, WindowClosingEventArgs eventArgs)
    {
        if (eventArgs.CloseReason is WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown)
        {
            SaveLastPlacement();
        }
        else if (!entry.ViewModel.IsPinned && _windows.Contains(entry))
        {
            eventArgs.Cancel = true;
            Hide(entry);
        }
    }

    private void SaveLastPlacement()
    {
        if (!_isShuttingDown && _windows.Find(static window => window.Window.IsVisible && !window.ViewModel.IsPinned) is { } entry)
        {
            placementService.Save(entry.Window);
        }

        _isShuttingDown = true;
    }

    private void Hide(WindowEntry entry)
    {
        if (!entry.Window.IsVisible)
        {
            return;
        }

        if (_windows.Find(static window => window is { IsNew: false, Window.IsVisible: false }) is { } hiddenWindow)
        {
            Close(hiddenWindow);
        }

        placementService.Save(entry.Window);
        entry.StopPlacementAboveRevit();
        entry.Window.Hide();
        entry.ViewModel.OnClosed();
    }

    private void CloseWindows()
    {
        SaveLastPlacement();

        foreach (var entry in _windows.ToArray())
        {
            Close(entry);
        }
    }

    private void Close(WindowEntry entry)
    {
        _windows.Remove(entry);
        entry.Window.Close();
    }

    private void Release(WindowEntry entry)
    {
        _windows.Remove(entry);
        entry.StopPlacementAboveRevit();
        entry.Scope.Dispose();
    }

    private void OnSessionStateChanged(object? sender, EventArgs eventArgs)
    {
        UpdateDocuments();
    }

    private void OnPinnedViewModelPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(LookupWindowViewModel.IsFollowing))
        {
            AssignActiveDocument();
        }
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        foreach (var entry in _windows.ToArray())
        {
            entry.StopPlacementAboveRevit();
            PlaceAboveRevit(entry);
        }
    }

    private void PlaceAboveRevit(WindowEntry entry)
    {
        if (settings.Current.IsAboveRevit && entry.Window.IsVisible)
        {
            entry.PlacementAboveRevit = revitMainWindow.PlaceAbove(entry.Window);
        }
    }

    [LoggerMessage(LogLevel.Information, "The window is open for {ObjectCount} objects")]
    private static partial void LogWindowShown(ILogger logger, int objectCount);

    /// <summary>
    ///     Represents a window with its service scope.
    /// </summary>
    /// <param name="Window">The window.</param>
    /// <param name="ViewModel">The view model of the window.</param>
    /// <param name="Scope">The scope with the views and the view models of the sections.</param>
    private sealed record WindowEntry(LookupWindow Window, LookupWindowViewModel ViewModel, IServiceScope Scope)
    {
        /// <summary>
        ///     Gets or sets a value indicating whether the window was never visible.
        /// </summary>
        public bool IsNew { get; set; } = true;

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

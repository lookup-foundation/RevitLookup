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
using Avalonia.Styling;
using LookupFoundation.UI.Avalonia.Playground.Appearance;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.Desktop.About.Updates;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Events;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Playground.Revit.Model.Updates;
using RevitLookup.Updates.Releases;

namespace RevitLookup.Playground.Gallery.Emulators;

/// <summary>
///     Opens the RevitLookup window for an emulated Revit in the process of the gallery.
/// </summary>
internal sealed partial class EmulatedWindow : IDisposable
{
    private readonly IAppearanceService _appearanceService;
    private readonly ILoggerFactory _loggerFactory;
    private readonly IDisposable _openHandler;
    private readonly List<MainWindow> _windows = [];
    private EmulatedDesktop? _desktop;
    private (int RevitVersion, ModelSize ModelSize) _model;
    private Section _section;
    private GitHubServer? _server;
    private EmulatedUpdates? _updates;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedWindow" /> class.
    /// </summary>
    /// <param name="appearanceService">The theme of the gallery, which is also the theme of the window.</param>
    /// <param name="loggerFactory">The factory of the loggers.</param>
    public EmulatedWindow(IAppearanceService appearanceService, ILoggerFactory loggerFactory)
    {
        _appearanceService = appearanceService;
        _loggerFactory = loggerFactory;

        _appearanceService.ActualThemeVariantChanged += OnActualThemeVariantChanged;
        _openHandler = Window.WindowOpenedEvent.AddClassHandler<MainWindow>((window, _) => AddWindow(window));
    }

    /// <summary>
    ///     Gets or sets the time in which Revit reads a member.
    /// </summary>
    public MemberDelay MemberDelay
    {
        get;
        set
        {
            field = value;
            _desktop?.MemberDelay = value;
        }
    } = new();

    /// <summary>
    ///     Shows a section of the window.
    /// </summary>
    /// <param name="revitVersion">The year of Revit.</param>
    /// <param name="modelSize">The size of the open model.</param>
    /// <param name="section">The section.</param>
    /// <returns>A task that represents the request.</returns>
    public Task ShowSectionAsync(int revitVersion, ModelSize modelSize, Section section)
    {
        return ShowAsync(revitVersion, modelSize, section, static _ => []);
    }

    /// <summary>
    ///     Shows elements in the window.
    /// </summary>
    /// <param name="revitVersion">The year of Revit.</param>
    /// <param name="modelSize">The size of the open model.</param>
    /// <param name="category">The name of the category.</param>
    /// <param name="maximumCount">The maximum number of the elements.</param>
    /// <returns>A task that represents the request.</returns>
    public Task ShowElementsAsync(int revitVersion, ModelSize modelSize, string category, int maximumCount)
    {
        return ShowAsync(revitVersion, modelSize, Section.Model, document => document.GetElements(category).Take(maximumCount));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _appearanceService.ActualThemeVariantChanged -= OnActualThemeVariantChanged;
        Close();
        _server?.Dispose();
        _openHandler.Dispose();
    }

    private async Task ShowAsync(int revitVersion, ModelSize modelSize, Section section, Func<SampleDocument, IEnumerable<SampleElement>> selectElements)
    {
        if (_desktop is null || _model != (revitVersion, modelSize))
        {
            Close();
            _model = (revitVersion, modelSize);
            _server ??= GitHubServer.Start();
            _updates = new EmulatedUpdates(revitVersion, ReleaseCatalog.FirstVersion, GitHubReleases.Create(_server.Address), TimeProvider.System, _loggerFactory);
            _desktop = new EmulatedDesktop(revitVersion, modelSize, _loggerFactory, _updates) { MemberDelay = MemberDelay };
            await _desktop.ConnectAsync();

            ShowTheme();
            _ = RunWindowsAsync(_desktop.Services);
        }

        _section = section;
        if (_windows is [var window, ..])
        {
            ShowSection(window);
        }

        await _desktop.Addin.OpenWindowAsync(selectElements(_desktop.Addin.Revit.Session.ActiveDocument!).Select(static element => element.Object));
    }

    private async Task RunWindowsAsync(IServiceProvider services)
    {
        var cancellationToken = services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        BackgroundService[] windowServices = [services.GetRequiredService<EventRecorder>(), services.GetRequiredService<UpdateMonitor>(), services.GetRequiredService<WindowService>()];

        try
        {
            foreach (var windowService in windowServices)
            {
                await windowService.StartAsync(cancellationToken);
            }

            await Task.WhenAll(windowServices.Select(static windowService => windowService.ExecuteTask!));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            LogWindowsFailed(_loggerFactory.CreateLogger<EmulatedWindow>(), exception);
        }
    }

    private void AddWindow(MainWindow window)
    {
        if (_windows.Contains(window))
        {
            return;
        }

        _windows.Add(window);
        window.Closed += (_, _) => _windows.Remove(window);

        if (_windows.Count == 1)
        {
            ShowSection(window);
        }
    }

    private void ShowSection(MainWindow window)
    {
        ((MainViewModel)window.DataContext!).Section = _section;
    }

    private void ShowTheme()
    {
        var theme = _appearanceService.ActualThemeVariant == ThemeVariant.Dark ? WindowTheme.Dark : WindowTheme.Light;
        _desktop?.Services.GetRequiredService<SettingsFile<GeneralSettings>>().Update(settings => settings with { Theme = theme });
    }

    private void Close()
    {
        // The window of a document cancels its closing
        foreach (var window in _windows.ToArray())
        {
            window.PlatformImpl?.Dispose();
        }

        _windows.Clear();
        _desktop?.Dispose();
        _desktop = null;
        _updates?.Dispose();
        _updates = null;
    }

    private void OnActualThemeVariantChanged(object? sender, EventArgs eventArgs)
    {
        ShowTheme();
    }

    [LoggerMessage(LogLevel.Critical, "The window could not be opened")]
    private static partial void LogWindowsFailed(ILogger logger, Exception exception);
}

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
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Gallery.Emulators;

/// <summary>
///     Opens the RevitLookup window for an emulated Revit in the process of the gallery.
/// </summary>
internal sealed class PageWindow : IDisposable
{
    private readonly SemaphoreSlim _access = new(initialCount: 1);
    private readonly IAppearanceService _appearanceService;
    private readonly IDisposable _openHandler;
    private readonly PageRevit _revit;
    private readonly List<MainWindow> _windows = [];
    private PageDesktop? _desktop;
    private (int RevitVersion, ModelSize ModelSize) _model;
    private Section _section;

    /// <summary>
    ///     Initializes a new instance of the <see cref="PageWindow" /> class.
    /// </summary>
    /// <param name="appearanceService">The theme of the gallery, which is also the theme of the window.</param>
    /// <param name="revit">The emulated Revit that opens the window.</param>
    public PageWindow(IAppearanceService appearanceService, PageRevit revit)
    {
        _appearanceService = appearanceService;
        _revit = revit;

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
        CloseWindows();
        _openHandler.Dispose();
    }

    private async Task ShowAsync(int revitVersion, ModelSize modelSize, Section section, Func<SampleDocument, IEnumerable<SampleElement>> selectElements)
    {
        var desktop = await StartRevitAsync(revitVersion, modelSize);

        _section = section;
        if (_windows is [var window, ..])
        {
            ShowSection(window);
        }

        await desktop.Addin.OpenWindowAsync(selectElements(desktop.Addin.Revit.Session.ActiveDocument!).Select(static element => element.Object));
    }

    private async Task<PageDesktop> StartRevitAsync(int revitVersion, ModelSize modelSize)
    {
        await _access.WaitAsync();

        try
        {
            if (_desktop is null || _model != (revitVersion, modelSize))
            {
                CloseWindows();
                _desktop = null;
                _desktop = await _revit.StartAsync(revitVersion, modelSize);
                _desktop.MemberDelay = MemberDelay;
                _model = (revitVersion, modelSize);

                ShowTheme();
                _revit.StartWindowServices(_desktop);
            }

            return _desktop;
        }
        finally
        {
            _access.Release();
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

    private void CloseWindows()
    {
        // The window of a document cancels its closing
        foreach (var window in _windows.ToArray())
        {
            window.PlatformImpl?.Dispose();
        }

        _windows.Clear();
    }

    private void OnActualThemeVariantChanged(object? sender, EventArgs eventArgs)
    {
        ShowTheme();
    }
}

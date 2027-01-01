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

using Avalonia.Styling;
using Avalonia.Threading;
using LookupFoundation.UI.Avalonia.Playground.Appearance;
using Microsoft.Extensions.Hosting;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Playground.Gallery.Emulators;

/// <summary>
///     Writes the theme of the gallery into the settings of the RevitLookup window.
/// </summary>
/// <param name="appearanceService">The theme of the gallery.</param>
/// <param name="settings">The settings of the window, which are available after the connection to Revit.</param>
internal sealed class PageTheme(IAppearanceService appearanceService, SettingsFile<GeneralSettings> settings) : IHostedService
{
    /// <inheritdoc />
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            appearanceService.ActualThemeVariantChanged += OnActualThemeVariantChanged;
            WriteTheme();
        });
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        appearanceService.ActualThemeVariantChanged -= OnActualThemeVariantChanged;

        return Task.CompletedTask;
    }

    private void WriteTheme()
    {
        var theme = appearanceService.ActualThemeVariant == ThemeVariant.Dark ? WindowTheme.Dark : WindowTheme.Light;
        settings.Update(current => current with { Theme = theme });
    }

    private void OnActualThemeVariantChanged(object? sender, EventArgs eventArgs)
    {
        WriteTheme();
    }
}

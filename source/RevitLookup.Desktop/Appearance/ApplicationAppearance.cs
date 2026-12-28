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
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;

namespace RevitLookup.Desktop.Appearance;

/// <summary>
///     Applies the theme and the accent color to every window.
/// </summary>
/// <param name="settings">The settings with the theme and the source of the accent color.</param>
/// <param name="session">The session with the theme of Revit.</param>
internal sealed class ApplicationAppearance(SettingsFile<GeneralSettings> settings, RevitSession session) : IDisposable
{
    private Application? _application;

    /// <summary>
    ///     Applies the settings to the application and follows their changes and the changes of Revit and the system.
    /// </summary>
    /// <param name="application">The application with the windows.</param>
    public void Attach(Application application)
    {
        _application = application;

        settings.Changed += OnSettingsChanged;
        session.StateChanged += OnSessionStateChanged;
        application.PlatformSettings?.ColorValuesChanged += OnSystemColorsChanged;

        Apply();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        settings.Changed -= OnSettingsChanged;
        session.StateChanged -= OnSessionStateChanged;
        _application?.PlatformSettings?.ColorValuesChanged -= OnSystemColorsChanged;
    }

    private void Apply()
    {
        if (_application is null)
        {
            return;
        }

        _application.RequestedThemeVariant = settings.Current.Theme switch
        {
            WindowTheme.Light => ThemeVariant.Light,
            WindowTheme.Dark => ThemeVariant.Dark,
            _ => GetSystemTheme()
        };

        foreach (var (key, color) in GetAccentColors(_application))
        {
            _application.Resources[key] = color;
        }
    }

    // Avalonia replaces the default variant with the theme of the system
    private ThemeVariant GetSystemTheme()
    {
        return session.State.Theme switch
        {
            RevitTheme.Light => ThemeVariant.Light,
            RevitTheme.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }

    private IReadOnlyList<(string Key, Color Color)> GetAccentColors(Application application)
    {
        if (!settings.Current.HasWindowsAccentColor || application.PlatformSettings is not { } platformSettings)
        {
            return AccentColors.Default;
        }

        return AccentColors.CreateShades(platformSettings.GetColorValues().AccentColor1);
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        Apply();
    }

    private void OnSessionStateChanged(object? sender, EventArgs eventArgs)
    {
        Dispatcher.UIThread.Post(Apply);
    }

    private void OnSystemColorsChanged(object? sender, PlatformColorValues eventArgs)
    {
        Apply();
    }
}

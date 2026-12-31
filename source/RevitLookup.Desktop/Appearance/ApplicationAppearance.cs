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
    private Avalonia.Application? _application;

    /// <summary>
    ///     An event that is raised when the theme of the windows changes.
    /// </summary>
    public event EventHandler? ThemeChanged;

    /// <summary>
    ///     Gets a value indicating whether the windows have the dark theme.
    /// </summary>
    public bool IsDark => _application?.ActualThemeVariant == ThemeVariant.Dark;

    /// <summary>
    ///     Applies the settings to the application and follows their changes and the theme of Revit.
    /// </summary>
    /// <param name="application">The application with the windows.</param>
    public void Attach(Avalonia.Application application)
    {
        _application = application;

        application.ActualThemeVariantChanged += OnApplicationThemeChanged;
        settings.Changed += OnSettingsChanged;
        session.StateChanged += OnSessionStateChanged;

        Apply();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _application?.ActualThemeVariantChanged -= OnApplicationThemeChanged;
        settings.Changed -= OnSettingsChanged;
        session.StateChanged -= OnSessionStateChanged;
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

        ApplyAccentColors(_application.Resources);
    }

    // Without the resources of the application, the styles of the library read the accent color of Windows
    private void ApplyAccentColors(IResourceDictionary resources)
    {
        foreach (var (key, color) in AccentColors.Default)
        {
            if (settings.Current.HasWindowsAccentColor)
            {
                resources.Remove(key);
            }
            else
            {
                resources[key] = color;
            }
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

    private void OnApplicationThemeChanged(object? sender, EventArgs eventArgs)
    {
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        Apply();
    }

    private void OnSessionStateChanged(object? sender, EventArgs eventArgs)
    {
        Dispatcher.UIThread.Post(Apply);
    }
}

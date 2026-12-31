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

using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Settings.General;

/// <summary>
///     Represents the page with the settings of the windows.
/// </summary>
/// <remarks>Each property reads the current settings, and a change in one window appears in the other windows.</remarks>
internal sealed class GeneralPageViewModel : SettingsPageViewModel, IDisposable
{
    // The internal units of Revit are feet: the number is a width of 125 mm with ten digits
    private const string ExampleNumber = "0.4101049869";

    private static readonly int?[] DecimalDigitCounts = [null, 2, 3, 6];

    private readonly SettingsFile<GeneralSettings> _settings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="GeneralPageViewModel" /> class.
    /// </summary>
    /// <param name="settings">The settings of the page.</param>
    /// <param name="session">The session with the capabilities of Revit.</param>
    public GeneralPageViewModel(SettingsFile<GeneralSettings> settings, RevitSession session)
    {
        _settings = settings;
        SystemThemeName = session.HasCapability(RevitCapability.Theme) ? "Sync with Revit" : "Sync with OS";

        settings.Changed += OnSettingsChanged;
    }

    /// <inheritdoc />
    public override string Name => "General";

    /// <inheritdoc />
    public override Symbol Icon => Symbol.Options;

    /// <summary>
    ///     Gets the name of the theme that follows another application.
    /// </summary>
    public string SystemThemeName { get; }

    /// <summary>
    ///     Gets or sets the index of the theme in the order system, light, dark.
    /// </summary>
    /// <remarks>A list without a selected item sends -1, and the theme is unchanged.</remarks>
    public int ThemeIndex
    {
        get => (int)_settings.Current.Theme;
        set => _settings.Update(settings => value < 0 ? settings : settings with { Theme = (WindowTheme)value });
    }

    /// <summary>
    ///     Gets or sets the index of the background in the order solid, blur, acrylic, Mica.
    /// </summary>
    /// <remarks>A control without a selected item sends -1, and the background is unchanged.</remarks>
    public int BackgroundIndex
    {
        get => (int)_settings.Current.Background;
        set => _settings.Update(settings => value < 0 ? settings : settings with { Background = (WindowBackground)value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the accent color comes from the personalization of Windows.
    /// </summary>
    public bool HasWindowsAccentColor
    {
        get => _settings.Current.HasWindowsAccentColor;
        set => _settings.Update(settings => settings with { HasWindowsAccentColor = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the windows are always in front of the main window of Revit.
    /// </summary>
    public bool IsAboveRevit
    {
        get => _settings.Current.IsAboveRevit;
        set => _settings.Update(settings => settings with { IsAboveRevit = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the window opens with the place and the size of its last use.
    /// </summary>
    public bool IsWindowSizeRemembered
    {
        get => _settings.Current.IsWindowSizeRemembered;
        set => _settings.Update(settings => settings with { IsWindowSizeRemembered = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the parents and the groups of the first visible row remain at the top of the trees and the lists.
    /// </summary>
    public bool HasStickyLines
    {
        get => _settings.Current.HasStickyLines;
        set => _settings.Update(settings => settings with { HasStickyLines = value });
    }

    /// <summary>
    ///     Gets or sets the maximum number of parents at the top of a tree.
    /// </summary>
    public int MaxStickyLineCount
    {
        get => _settings.Current.MaxStickyLineCount;
        set => _settings.Update(settings => settings with { MaxStickyLineCount = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the tab Modify has the button Inspect Selection.
    /// </summary>
    public bool HasModifyTabButton
    {
        get => _settings.Current.HasModifyTabButton;
        set => _settings.Update(settings => settings with { HasModifyTabButton = value });
    }

    /// <summary>
    ///     Gets or sets the index of the unit system in the order project units, metric, imperial.
    /// </summary>
    /// <remarks>A control without a selected item sends -1, and the unit system is unchanged.</remarks>
    public int UnitSystemIndex
    {
        get => (int)_settings.Current.UnitSystem;
        set => _settings.Update(settings => value < 0 ? settings : settings with { UnitSystem = (UnitSystem)value });
    }

    /// <summary>
    ///     Gets or sets the index of the number of digits in the order all, 2, 3, 6.
    /// </summary>
    /// <remarks>If the file contains another number, no item is selected. A control without a selected item sends -1, and the number is unchanged.</remarks>
    public int RoundingIndex
    {
        get => Array.IndexOf(DecimalDigitCounts, _settings.Current.DecimalDigitCount);
        set => _settings.Update(settings => value < 0 ? settings : settings with { DecimalDigitCount = DecimalDigitCounts[value] });
    }

    /// <summary>
    ///     Gets a number with the selected digits.
    /// </summary>
    public string RoundingExample
    {
        get
        {
            var number = NumberText.Round(ExampleNumber, _settings.Current.DecimalDigitCount);

            return number == ExampleNumber ? $"Example: {number}" : $"Example: {number}. A copied value has all digits: {ExampleNumber}.";
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _settings.Changed -= OnSettingsChanged;
    }

    /// <inheritdoc />
    protected override void RestoreDefaults()
    {
        _settings.Update(_ => new GeneralSettings());
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(string.Empty);
    }
}

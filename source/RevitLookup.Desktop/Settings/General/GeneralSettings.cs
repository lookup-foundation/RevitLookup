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

using RevitLookup.Desktop.Appearance;

namespace RevitLookup.Desktop.Settings.General;

/// <summary>
///     Represents the settings of the page General.
/// </summary>
internal sealed record GeneralSettings
{
    /// <summary>
    ///     Gets or initializes the theme of the windows.
    /// </summary>
    public WindowTheme Theme { get; init; }

    /// <summary>
    ///     Gets or initializes the background behind the islands of a window.
    /// </summary>
    public WindowBackground Background { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the accent color comes from the personalization of Windows.
    /// </summary>
    public bool HasWindowsAccentColor { get; init; } = true;

    /// <summary>
    ///     Gets or initializes a value indicating whether the windows are above the main window of Revit.
    /// </summary>
    public bool IsAboveRevit { get; init; } = true;

    /// <summary>
    ///     Gets or initializes a value indicating whether the window opens with the place and the size of its last use.
    /// </summary>
    public bool IsWindowSizeRemembered { get; init; }
}

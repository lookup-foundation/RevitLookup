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

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Icons;

namespace RevitLookup.Desktop.Sections.Settings;

/// <summary>
///     Represents a page of the section Settings.
/// </summary>
internal abstract partial class SettingsPageViewModel : ObservableObject
{
    /// <summary>
    ///     Gets the name of the page.
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    ///     Gets the icon of the page.
    /// </summary>
    public abstract Symbol Icon { get; }

    /// <summary>
    ///     Gets a value indicating whether the page has settings with defaults.
    /// </summary>
    public bool HasDefaults => RestoreDefaultsCommand is not null;

    /// <summary>
    ///     Gets the command that returns the settings of the page to their defaults, or <see langword="null" /> if the page has no settings with defaults.
    /// </summary>
    public virtual IRelayCommand? RestoreDefaultsCommand => null;

    /// <summary>
    ///     Gets the pages below the page in the list.
    /// </summary>
    public virtual IReadOnlyList<SettingsPageViewModel> Children => [];

    /// <summary>
    ///     Gets or sets a value indicating whether the list shows the pages below the page.
    /// </summary>
    [ObservableProperty]
    public partial bool IsExpanded { get; set; }

    /// <summary>
    ///     Discards the choices that a person made until the window closes.
    /// </summary>
    public virtual void OnWindowClosed()
    {
    }
}

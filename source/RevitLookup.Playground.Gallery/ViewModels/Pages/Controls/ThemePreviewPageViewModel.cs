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
using CommunityToolkit.Mvvm.ComponentModel;
using LookupFoundation.UI.Avalonia.Playground.Markup;
using RevitLookup.Desktop.Sections.Settings.General;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="ThemePreview" />.
/// </summary>
internal sealed partial class ThemePreviewPageViewModel : ObservableObject
{
    /// <summary>
    ///     Gets the themes.
    /// </summary>
    public static IReadOnlyList<ThemeVariant> Themes { get; } = [ThemeVariant.Light, ThemeVariant.Dark];

    /// <summary>
    ///     Gets or sets the theme of the picture.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDark), nameof(Xaml))]
    public partial ThemeVariant RequestedThemeVariant { get; set; } = ThemeVariant.Light;

    /// <summary>
    ///     Gets a value indicating whether the picture has the colors of the dark window.
    /// </summary>
    public bool IsDark => RequestedThemeVariant == ThemeVariant.Dark;

    /// <summary>
    ///     Gets the XAML of the picture with the selected theme.
    /// </summary>
    public string Xaml => XamlSnippet.WriteElement("ThemeVariantScope",
        [("RequestedThemeVariant", $"{RequestedThemeVariant}")],
        XamlSnippet.WriteElement("general:ThemePreview", [("Classes", IsDark ? "dark" : null)]));
}

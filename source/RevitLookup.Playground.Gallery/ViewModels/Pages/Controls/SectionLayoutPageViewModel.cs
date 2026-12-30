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
using LookupFoundation.UI.Avalonia.Playground.Markup;
using RevitLookup.Desktop.Sections;

namespace RevitLookup.Playground.Gallery.ViewModels.Pages.Controls;

/// <summary>
///     Represents the options of <see cref="SectionLayout" />.
/// </summary>
internal sealed partial class SectionLayoutPageViewModel : ObservableObject
{
    /// <summary>
    ///     The first step of the slider above 518, the width of three islands with the minimum width of 170 and of the two gaps between them.
    /// </summary>
    public const double MinimumWidth = 520;

    /// <summary>
    ///     The width of the initial side (328), of a sufficient content (400), of the initial details (312), and of the two gaps between them.
    /// </summary>
    public const double MaximumWidth = 1048;

    /// <summary>
    ///     Gets or sets the width of the section.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial double Width { get; set; } = MaximumWidth;

    /// <summary>
    ///     Gets or sets a value indicating whether the section has an island at the left.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Side), nameof(Xaml))]
    public partial bool HasSide { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether the section has an island at the right.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Details), nameof(Xaml))]
    public partial bool HasDetails { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether the section has a bar below the islands.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Footer), nameof(Xaml))]
    public partial bool HasFooter { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether the island at the right is visible.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial bool IsDetailsVisible { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether the panel at the bottom is visible.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Xaml))]
    public partial bool IsBottomVisible { get; set; }

    /// <summary>
    ///     Gets the content of the island at the left.
    /// </summary>
    public string? Side => HasSide ? "Side" : null;

    /// <summary>
    ///     Gets the content of the island at the right.
    /// </summary>
    public string? Details => HasDetails ? "Details" : null;

    /// <summary>
    ///     Gets the content of the bar below the islands.
    /// </summary>
    public string? Footer => HasFooter ? "Footer" : null;

    /// <summary>
    ///     Gets the XAML of the section with the selected options.
    /// </summary>
    public string Xaml => XamlSnippet.WriteElement("sections:SectionLayout",
    [
        ("Width", $"{Width}"),
        ("Header", "Header"),
        ("Side", Side),
        ("Tools", "Tools"),
        ("Details", Details),
        ("Bottom", "Bottom"),
        ("BottomHeight", "120"),
        ("Footer", Footer),
        XamlSnippet.Attribute("IsBottomVisible", IsBottomVisible, defaultValue: false),
        XamlSnippet.Attribute("IsDetailsVisible", IsDetailsVisible, defaultValue: true)
    ], "Content");
}

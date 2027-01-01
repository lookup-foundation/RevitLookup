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

using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Geometry.Styles;
using RevitLookup.Desktop.Geometry.Styles.Definitions;

namespace RevitLookup.Desktop.Sections.Settings.Geometry;

/// <summary>
///     Represents the page with all kinds of geometry that Revit can show.
/// </summary>
internal sealed class GeometryPageViewModel : SettingsPageViewModel, IDisposable
{
    private readonly ApplicationAppearance _appearance;
    private readonly ColorSetChoice _choice;
    private readonly GeometryStyles _styles;

    /// <summary>
    ///     Initializes a new instance of the <see cref="GeometryPageViewModel" /> class.
    /// </summary>
    /// <param name="styles">The kinds.</param>
    /// <param name="appearance">The theme of the window, which determines the first colors of the previews.</param>
    public GeometryPageViewModel(GeometryStyles styles, ApplicationAppearance appearance)
    {
        _styles = styles;
        _appearance = appearance;
        _choice = new ColorSetChoice(GetWindowSet());
        Children = styles.Shapes.Select(shape => new ShapePageViewModel(shape, _choice)).ToArray();

        appearance.ThemeChanged += OnThemeChanged;
    }

    /// <inheritdoc />
    public override string Name => "Geometry";

    /// <inheritdoc />
    public override Symbol Icon => Symbol.Color;

    /// <inheritdoc />
    public override IRelayCommand RestoreDefaultsCommand => _styles.ResetCommand;

    /// <inheritdoc />
    public override IReadOnlyList<SettingsPageViewModel> Children { get; }

    /// <inheritdoc />
    public override void OnWindowClosed()
    {
        _choice.Reset();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _appearance.ThemeChanged -= OnThemeChanged;
    }

    private ColorSet GetWindowSet()
    {
        return _appearance.IsDark ? ColorSet.Dark : ColorSet.Light;
    }

    private void OnThemeChanged(object? sender, EventArgs eventArgs)
    {
        _choice.UpdateDefaultSet(GetWindowSet());
    }
}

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
using RevitLookup.Desktop.Geometry.Options;

namespace RevitLookup.Desktop.Settings.Geometry;

/// <summary>
///     Represents the page with all kinds of geometry that Revit can show.
/// </summary>
/// <param name="options">The looks of the kinds.</param>
internal sealed class GeometryPageViewModel(GeometryOptions options) : SettingsPageViewModel
{
    /// <inheritdoc />
    public override string Name => "Geometry";

    /// <inheritdoc />
    public override Symbol Icon => Symbol.Color;

    /// <inheritdoc />
    public override IReadOnlyList<SettingsPageViewModel> Children { get; } = options.Shapes.Select(static shape => new ShapePageViewModel(shape)).ToArray();

    /// <inheritdoc />
    protected override void RestoreDefaults()
    {
        options.Reset();
    }
}

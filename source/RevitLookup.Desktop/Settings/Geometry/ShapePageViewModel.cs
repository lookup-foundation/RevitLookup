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
///     Represents the page with the look of one kind of geometry.
/// </summary>
/// <param name="options">The look of the kind.</param>
internal sealed class ShapePageViewModel(ShapeOptions options) : SettingsPageViewModel
{
    /// <summary>
    ///     Gets the look of the kind.
    /// </summary>
    public ShapeOptions Options => options;

    /// <inheritdoc />
    public override string Name => options.Name;

    /// <inheritdoc />
    public override Symbol Icon => options.Icon;

    /// <inheritdoc />
    protected override void RestoreDefaults()
    {
        options.Reset();
    }
}

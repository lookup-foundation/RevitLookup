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
using RevitLookup.Desktop.Geometry.Styles;

namespace RevitLookup.Desktop.Sections.Settings.Geometry;

/// <summary>
///     Represents the page of one kind of geometry.
/// </summary>
internal sealed class ShapePageViewModel : SettingsPageViewModel
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ShapePageViewModel" /> class.
    /// </summary>
    /// <param name="options">The kind.</param>
    /// <param name="choice">The choice of the colors, which the pages of all kinds in a window have in common.</param>
    public ShapePageViewModel(ShapeOptions options, ColorSetChoice choice)
    {
        Shape = new ShapeOptionsViewModel(options, choice);
        Shape.PropertyChanged += (_, _) => OnPropertyChanged(nameof(RestoreDefaultsCommand));
    }

    /// <summary>
    ///     Gets the preview, the parts, and the sizes of the kind.
    /// </summary>
    public ShapeOptionsViewModel Shape { get; }

    /// <inheritdoc />
    public override string Name => Shape.Options.Name;

    /// <inheritdoc />
    public override Symbol Icon => Shape.Options.Icon;

    /// <inheritdoc />
    public override IRelayCommand RestoreDefaultsCommand => Shape.Colors.ResetCommand;
}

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

using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using LookupFoundation.UI.Avalonia.Icons;

namespace RevitLookup.Desktop.Geometry.Options;

/// <summary>
///     Represents the visibility and the color of one part.
/// </summary>
/// <param name="definition">The part with its default color.</param>
/// <param name="shape">The kind that contains the part.</param>
internal sealed class PartOption(PartDefinition definition, ShapeOptions shape) : ObservableObject
{
    /// <summary>
    ///     Gets the name of the part.
    /// </summary>
    public string Name => definition.Name;

    /// <summary>
    ///     Gets the icon.
    /// </summary>
    public Symbol Icon => definition.Icon;

    /// <summary>
    ///     Gets the explanation of the name, or <see langword="null" /> if the name is enough.
    /// </summary>
    public string? Description => definition.Description;

    /// <summary>
    ///     Gets a value indicating whether a person can select the color of the part.
    /// </summary>
    public bool HasColor => definition.HasColor;

    /// <summary>
    ///     Gets or sets a value indicating whether the shape contains the part.
    /// </summary>
    public bool IsVisible
    {
        get => shape.Settings.GetPart(definition.Part).IsVisible;
        set => shape.Update(settings => settings.WithPart(settings.GetPart(definition.Part) with { IsVisible = value }));
    }

    /// <summary>
    ///     Gets or sets the color of the part.
    /// </summary>
    public Color Color
    {
        get => definition.GetColor(shape.Settings);
        set => shape.Update(settings => settings.WithPart(settings.GetPart(definition.Part) with { Color = PartDefinition.Format(value) }));
    }

    /// <summary>
    ///     Reports a change of the settings.
    /// </summary>
    public void Refresh()
    {
        OnPropertyChanged(string.Empty);
    }
}

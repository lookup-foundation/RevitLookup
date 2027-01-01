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

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Desktop.Geometry.Styles.Definitions;

namespace RevitLookup.Desktop.Geometry.Styles;

/// <summary>
///     Represents the transparency or a size of a kind of geometry.
/// </summary>
/// <param name="definition">The number with its limits.</param>
/// <param name="shape">The kind that has the number.</param>
internal sealed class SizeStyle(SizeDefinition definition, ShapeKindStyle shape) : ObservableObject
{
    /// <summary>
    ///     Gets the name, the limits, and the step.
    /// </summary>
    public SizeDefinition Definition => definition;

    /// <summary>
    ///     Gets or sets the number.
    /// </summary>
    public double Value
    {
        get => definition.GetValue(shape.Settings);
        set => shape.Update(settings => definition.Write(settings, value));
    }

    /// <summary>
    ///     Gets the number with its unit.
    /// </summary>
    public string Text => string.Create(CultureInfo.InvariantCulture, $"{Value:0} {definition.Unit}");

    /// <summary>
    ///     Gets a value indicating whether the number differs from its default.
    /// </summary>
    public bool HasChanges => !Value.Equals(definition.DefaultValue);

    /// <summary>
    ///     Reports a change of the settings.
    /// </summary>
    public void Refresh()
    {
        OnPropertyChanged(string.Empty);
    }
}

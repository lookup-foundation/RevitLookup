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

namespace RevitLookup.Desktop.Geometry.Options;

/// <summary>
///     Represents a number of a look with its limits.
/// </summary>
internal sealed record SizeDefinition
{
    /// <summary>
    ///     Gets the transparency of the surfaces of each kind.
    /// </summary>
    public static SizeDefinition Transparency { get; } = new()
    {
        Name = "Transparency",
        Icon = Symbol.TransparencySquare,
        Description = "Higher values reveal the model behind the shape",
        Unit = "%",
        Minimum = 0,
        Maximum = 100,
        Step = 10,
        DefaultValue = 20,
        Read = static settings => settings.TransparencyPercent,
        Write = static (settings, value) => settings with { TransparencyPercent = (int)value }
    };

    /// <summary>
    ///     Gets the distance between a face or a mesh and its drawing.
    /// </summary>
    public static SizeDefinition Extrusion { get; } = new()
    {
        Name = "Extrusion",
        Icon = Symbol.ArrowAutofitUp,
        Description = "Lifts the shape off the surface to make it easier to see",
        Unit = "mm",
        Minimum = 0,
        Maximum = 600,
        Step = 50,
        DefaultValue = 0,
        Read = static settings => settings.ExtrusionMillimeters,
        Write = static (settings, value) => settings with { ExtrusionMillimeters = value }
    };

    /// <summary>
    ///     Gets the diameter of the tube around a curve.
    /// </summary>
    public static SizeDefinition Diameter { get; } = new()
    {
        Name = "Diameter",
        Icon = Symbol.CircleLine,
        Description = "Thickness of the line in the model",
        Unit = "mm",
        Minimum = 5,
        Maximum = 150,
        Step = 5,
        DefaultValue = 50,
        Read = static settings => settings.DiameterMillimeters,
        Write = static (settings, value) => settings with { DiameterMillimeters = value }
    };

    /// <summary>
    ///     Gets the length of an axis of a point.
    /// </summary>
    public static SizeDefinition AxisLength { get; } = new()
    {
        Name = "Axis length",
        Icon = Symbol.AutoFitWidth,
        Description = "Size of the axes and planes around the point",
        Unit = "mm",
        Minimum = 50,
        Maximum = 600,
        Step = 50,
        DefaultValue = 150,
        HasProportionalArea = true,
        Read = static settings => settings.AxisLengthMillimeters,
        Write = static (settings, value) => settings with { AxisLengthMillimeters = value }
    };

    /// <summary>
    ///     Gets the size of the drawing of a solid relative to the solid.
    /// </summary>
    public static SizeDefinition Scale { get; } = new()
    {
        Name = "Scale",
        Icon = Symbol.ArrowMaximize,
        Description = "Enlarges a shape that is too small to see",
        Unit = "%",
        Minimum = 100,
        Maximum = 400,
        Step = 25,
        DefaultValue = 100,
        HasProportionalArea = true,
        Read = static settings => settings.ScalePercent,
        Write = static (settings, value) => settings with { ScalePercent = (int)value }
    };

    /// <summary>
    ///     Gets the name for a person.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets the icon.
    /// </summary>
    public required Symbol Icon { get; init; }

    /// <summary>
    ///     Gets the effect of a larger value.
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    ///     Gets the unit after the number.
    /// </summary>
    public required string Unit { get; init; }

    /// <summary>
    ///     Gets the smallest value.
    /// </summary>
    public required double Minimum { get; init; }

    /// <summary>
    ///     Gets the largest value.
    /// </summary>
    public required double Maximum { get; init; }

    /// <summary>
    ///     Gets the difference between two adjacent values of the slider.
    /// </summary>
    public required double Step { get; init; }

    /// <summary>
    ///     Gets the value before a change.
    /// </summary>
    public required double DefaultValue { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the area of the preview is proportional to the value.
    /// </summary>
    /// <remarks>
    ///     The length of the preview is proportional to every other size.
    ///     With a proportional length, a point with the smallest axes has a height of 13 pixels.
    /// </remarks>
    public bool HasProportionalArea { get; init; }

    /// <summary>
    ///     Gets the function that reads the changed value.
    /// </summary>
    public required Func<ShapeSettings, double?> Read { get; init; }

    /// <summary>
    ///     Gets the function that creates the settings with another value.
    /// </summary>
    public required Func<ShapeSettings, double, ShapeSettings> Write { get; init; }

    /// <summary>
    ///     Reads the value within the limits.
    /// </summary>
    /// <param name="settings">The settings of the shape.</param>
    /// <returns>The value.</returns>
    public double GetValue(ShapeSettings settings)
    {
        return Math.Clamp(Read(settings) ?? DefaultValue, Minimum, Maximum);
    }

    /// <summary>
    ///     Finds the nearest value of the slider.
    /// </summary>
    /// <param name="value">A finite number, also outside the limits.</param>
    /// <returns>The nearest value. In the middle between two values, the method returns the larger one.</returns>
    public double GetNearestValue(double value)
    {
        return Math.Clamp(Minimum + Math.Round((value - Minimum) / Step, MidpointRounding.AwayFromZero) * Step, Minimum, Maximum);
    }

    /// <summary>
    ///     Reads the value for the preview.
    /// </summary>
    /// <param name="settings">The settings of the shape.</param>
    /// <returns>The value, whose maximum is <see cref="Maximum" />.</returns>
    /// <remarks>The formula of a map with proportional symbols: https://carto.com/blog/proportional-symbol-maps</remarks>
    public double GetPreviewValue(ShapeSettings settings)
    {
        var value = GetValue(settings);

        return HasProportionalArea ? Maximum * Math.Sqrt(value / Maximum) : value;
    }
}

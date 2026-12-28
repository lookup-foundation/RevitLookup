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
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Inspector.Details.Pictures;

namespace RevitLookup.Desktop.Geometry.Options;

/// <summary>
///     Represents a kind of geometry with its parts, its sizes, and their defaults.
/// </summary>
internal sealed record ShapeDefinition
{
    /// <summary>
    ///     The default color of the arrows.
    /// </summary>
    public static readonly Color ArrowColor = Color.FromRgb(0xFF, 0x59, 0x1E);

    private static readonly Color Blue = Color.FromRgb(0x1E, 0x90, 0xFF);
    private static readonly Color DarkBlue = Color.FromRgb(0x1E, 0x51, 0xFF);
    private static readonly Color LightBlue = Color.FromRgb(0x1E, 0xE3, 0xFF);

    /// <summary>
    ///     Gets the kinds in the order of the settings.
    /// </summary>
    public static IReadOnlyList<ShapeDefinition> All { get; } =
    [
        new()
        {
            Kind = ShapeKind.BoundingBox,
            Name = "Bounding box",
            Icon = Symbol.Cube,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Surface", Blue),
                new PartDefinition(ShapePart.Edges, "Edges", DarkBlue),
                new PartDefinition(ShapePart.Axes, "Axes", ArrowColor)
            ],
            Sizes = [SizeDefinition.Transparency with { DefaultValue = 60 }],
            Sample = ShapeSamples.Box,
            Read = static settings => settings.BoundingBox,
            Write = static (settings, shape) => settings with { BoundingBox = shape }
        },
        new()
        {
            Kind = ShapeKind.Face,
            Name = "Face",
            Icon = Symbol.Square,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Surface", Blue),
                new PartDefinition(ShapePart.Mesh, "Mesh", DarkBlue),
                new PartDefinition(ShapePart.Normals, "Normal", ArrowColor)
            ],
            Sizes =
            [
                SizeDefinition.Transparency,
                SizeDefinition.Extrusion
            ],
            Sample = ShapeSamples.Face,
            Read = static settings => settings.Face,
            Write = static (settings, shape) => settings with { Face = shape }
        },
        new()
        {
            Kind = ShapeKind.Mesh,
            Name = "Mesh",
            Icon = Symbol.Grid,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Surface", Blue),
                new PartDefinition(ShapePart.Mesh, "Mesh", DarkBlue),
                new PartDefinition(ShapePart.Normals, "Normals", ArrowColor)
            ],
            Sizes =
            [
                SizeDefinition.Transparency,
                SizeDefinition.Extrusion
            ],
            Sample = ShapeSamples.Mesh,
            Read = static settings => settings.Mesh,
            Write = static (settings, shape) => settings with { Mesh = shape }
        },
        new()
        {
            Kind = ShapeKind.Solid,
            Name = "Solid",
            Icon = Symbol.CubeMultiple,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Faces", Blue),
                new PartDefinition(ShapePart.Edges, "Edges", DarkBlue)
            ],
            Sizes =
            [
                SizeDefinition.Transparency,
                SizeDefinition.Scale
            ],
            Sample = ShapeSamples.Solid,
            Read = static settings => settings.Solid,
            Write = static (settings, shape) => settings with { Solid = shape }
        },
        new()
        {
            Kind = ShapeKind.Curve,
            Name = "Curve",
            Icon = Symbol.Line,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Surface", Blue),
                new PartDefinition(ShapePart.Curve, "Curve", DarkBlue),
                new PartDefinition(ShapePart.Direction, "Direction", ArrowColor)
            ],
            Sizes =
            [
                SizeDefinition.Transparency,
                SizeDefinition.Diameter
            ],
            Sample = ShapeSamples.Curve,
            Read = static settings => settings.Curve,
            Write = static (settings, shape) => settings with { Curve = shape }
        },
        new()
        {
            Kind = ShapeKind.CurveLoop,
            Name = "Curve loop",
            Icon = Symbol.Shapes,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Surface", Blue),
                new PartDefinition(ShapePart.Curve, "Curves", DarkBlue),
                new PartDefinition(ShapePart.Direction, "Direction", ArrowColor)
            ],
            Sizes =
            [
                SizeDefinition.Transparency,
                SizeDefinition.Diameter
            ],
            Sample = ShapeSamples.CurveLoop,
            Read = static settings => settings.CurveLoop,
            Write = static (settings, shape) => settings with { CurveLoop = shape }
        },
        new()
        {
            Kind = ShapeKind.Point,
            Name = "Point",
            Icon = Symbol.Location,
            Parts =
            [
                new PartDefinition(ShapePart.Planes, "Planes", DefaultColor: null),
                new PartDefinition(ShapePart.XAxis, "X axis", LightBlue),
                new PartDefinition(ShapePart.YAxis, "Y axis", Blue),
                new PartDefinition(ShapePart.ZAxis, "Z axis", DarkBlue)
            ],
            Sizes =
            [
                SizeDefinition.Transparency with { DefaultValue = 0 },
                SizeDefinition.AxisLength
            ],
            Sample = ShapeSamples.Point,
            Read = static settings => settings.Point,
            Write = static (settings, shape) => settings with { Point = shape }
        }
    ];

    /// <summary>
    ///     Gets the kind.
    /// </summary>
    public required ShapeKind Kind { get; init; }

    /// <summary>
    ///     Gets the name for a person.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets the icon.
    /// </summary>
    public required Symbol Icon { get; init; }

    /// <summary>
    ///     Gets the parts that a person can hide.
    /// </summary>
    public required IReadOnlyList<PartDefinition> Parts { get; init; }

    /// <summary>
    ///     Gets the transparency and the sizes.
    /// </summary>
    public required IReadOnlyList<SizeDefinition> Sizes { get; init; }

    /// <summary>
    ///     Gets an example for the settings.
    /// </summary>
    public required ShapePreview Sample { get; init; }

    /// <summary>
    ///     Gets the function that reads the settings of the kind.
    /// </summary>
    public required Func<GeometrySettings, ShapeSettings> Read { get; init; }

    /// <summary>
    ///     Gets the function that creates the settings with another look of the kind.
    /// </summary>
    public required Func<GeometrySettings, ShapeSettings, GeometrySettings> Write { get; init; }

    /// <summary>
    ///     Creates the look for Revit.
    /// </summary>
    /// <param name="settings">The settings of the kind.</param>
    /// <returns>The look.</returns>
    public ShapeStyle CreateStyle(ShapeSettings settings)
    {
        return CreateStyle(settings, static (size, settings) => size.GetValue(settings));
    }

    /// <summary>
    ///     Creates the picture of the example with the sizes.
    /// </summary>
    /// <param name="settings">The settings of the kind.</param>
    /// <returns>The picture. Its scale is equal for each value of a size.</returns>
    public ShapePicture? CreatePreview(ShapeSettings settings)
    {
        var style = CreateStyle(settings, static (size, settings) => size.GetPreviewValue(settings));
        var largestStyle = CreateStyle(settings, static (size, _) => size.Maximum);

        return ShapePicture.Create(Sample, style, largestStyle);
    }

    private ShapeStyle CreateStyle(ShapeSettings settings, Func<SizeDefinition, ShapeSettings, double> readSize)
    {
        var parts = Parts.Select(part => part.CreateStyle(settings)).ToArray();
        var completeSettings = Sizes.Aggregate(settings, (current, size) => size.Write(current, readSize(size, settings)));

        return new ShapeStyle
        {
            Color = parts.First(static part => part.Color is not null).Color!,
            TransparencyPercent = completeSettings.TransparencyPercent.GetValueOrDefault(),
            Parts = parts,
            ExtrusionMillimeters = completeSettings.ExtrusionMillimeters,
            DiameterMillimeters = completeSettings.DiameterMillimeters,
            AxisLengthMillimeters = completeSettings.AxisLengthMillimeters,
            ScalePercent = completeSettings.ScalePercent
        };
    }
}

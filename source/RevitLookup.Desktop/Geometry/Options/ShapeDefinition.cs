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
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Desktop.Geometry.Options;

/// <summary>
///     Represents a kind of geometry with its parts, its sizes, and their defaults.
/// </summary>
internal sealed record ShapeDefinition
{
    private static readonly Color Orange = Color.FromRgb(0xFF, 0x59, 0x1E);

    // X is red, Y is green, and Z is blue, as in 3ds Max. These shades of Fluent 2 have a contrast of at least 3:1 to a card in both themes and to a white and a black view
    private static readonly Color AxisRed = Color.FromRgb(0xD7, 0x49, 0x4C);
    private static readonly Color AxisGreen = Color.FromRgb(0x21, 0x8C, 0x21);
    private static readonly Color AxisBlue = Color.FromRgb(0x00, 0x78, 0xD4);

    /// <summary>
    ///     Gets the kinds in the order of the settings.
    /// </summary>
    public static IReadOnlyList<ShapeDefinition> All { get; } =
    [
        new()
        {
            Kind = ShapeKind.BoundingBox,
            Name = "Bounding box",
            Description = "Box around an element",
            Icon = Symbol.Cube,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Surface", static colorSet => colorSet.SurfaceColor),
                new PartDefinition(ShapePart.Edges, "Edges", static colorSet => colorSet.LineColor),
                new PartDefinition(ShapePart.Axes, "Axes", static _ => Orange)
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
            Description = "Surface of a wall, a floor, or another solid",
            Icon = Symbol.Square,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Surface", static colorSet => colorSet.SurfaceColor),
                new PartDefinition(ShapePart.Mesh, "Mesh", static colorSet => colorSet.LineColor) { Description = "Triangles that form the surface" },
                new PartDefinition(ShapePart.Normals, "Normal", static _ => Orange) { Description = "Direction that the surface faces" }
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
            Description = "Surface made of triangles, for example topography",
            Icon = Symbol.Grid,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Surface", static colorSet => colorSet.SurfaceColor),
                new PartDefinition(ShapePart.Mesh, "Mesh", static colorSet => colorSet.LineColor) { Description = "Triangles that form the surface" },
                new PartDefinition(ShapePart.Normals, "Normals", static _ => Orange) { Description = "Direction that the surface faces" }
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
            Description = "Body of an element, for example a beam",
            Icon = Symbol.CubeMultiple,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Faces", static colorSet => colorSet.SurfaceColor),
                new PartDefinition(ShapePart.Edges, "Edges", static colorSet => colorSet.LineColor)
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
            Description = "Line, arc, or edge",
            Icon = Symbol.Line,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Surface", static colorSet => colorSet.SurfaceColor),
                new PartDefinition(ShapePart.Curve, "Curve", static colorSet => colorSet.LineColor),
                new PartDefinition(ShapePart.Direction, "Direction", static _ => Orange) { Description = "Arrows from the start to the end" }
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
            Description = "Outline, for example the boundary of a floor",
            Icon = Symbol.Shapes,
            Parts =
            [
                new PartDefinition(ShapePart.Surface, "Surface", static colorSet => colorSet.SurfaceColor),
                new PartDefinition(ShapePart.Curve, "Curves", static colorSet => colorSet.LineColor),
                new PartDefinition(ShapePart.Direction, "Direction", static _ => Orange) { Description = "Arrows from the start to the end" }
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
            Description = "Position in the model",
            Icon = Symbol.Location,
            Parts =
            [
                new PartDefinition(ShapePart.Planes, "Planes", ReadDefaultColor: null) { Description = "Squares between the axes" },
                new PartDefinition(ShapePart.XAxis, "X axis", static _ => AxisRed),
                new PartDefinition(ShapePart.YAxis, "Y axis", static _ => AxisGreen),
                new PartDefinition(ShapePart.ZAxis, "Z axis", static _ => AxisBlue)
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
    ///     Gets the meaning of the kind.
    /// </summary>
    public required string Description { get; init; }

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
    /// <param name="colorSet">The set with the colors.</param>
    /// <returns>The look.</returns>
    public ShapeStyle CreateStyle(ShapeSettings settings, ColorSet colorSet)
    {
        return CreateStyle(settings, colorSet, static (size, settings) => size.GetValue(settings));
    }

    /// <summary>
    ///     Creates the geometry of the example with the sizes.
    /// </summary>
    /// <param name="settings">The settings of the kind.</param>
    /// <returns>The geometry.</returns>
    public Geometry3D? CreatePreview(ShapeSettings settings)
    {
        return Sample.CreateGeometry(CreateStyle(settings, ColorSet.Light, static (size, settings) => size.GetPreviewValue(settings)));
    }

    /// <summary>
    ///     Creates the geometry of the example with the largest sizes.
    /// </summary>
    /// <returns>The geometry.</returns>
    public Geometry3D? CreatePreviewFrame()
    {
        return Sample.CreateGeometry(CreateStyle(new ShapeSettings(), ColorSet.Light, static (size, _) => size.Maximum));
    }

    private ShapeStyle CreateStyle(ShapeSettings settings, ColorSet colorSet, Func<SizeDefinition, ShapeSettings, double> readSize)
    {
        var parts = Parts.Select(part => part.CreateStyle(settings, colorSet)).ToArray();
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

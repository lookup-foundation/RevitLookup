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

using Avalonia;
using Avalonia.Media;
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Desktop.Geometry;

/// <summary>
///     Contains the attached property that draws a <see cref="GeometryView" /> with the look of a shape in Revit.
/// </summary>
internal static partial class ShapeAppearance
{
    static ShapeAppearance()
    {
        StyleProperty.Changed.AddClassHandler<GeometryView>(OnStyleChanged);
    }

    /// <summary>
    ///     Gets the look that specifies the colors, the transparency, and the hidden parts of the specified <see cref="GeometryView" />.
    /// </summary>
    /// <param name="view">The picture.</param>
    /// <returns>The look, or <see langword="null" /> if the picture has the colors of its theme.</returns>
    /// <remarks>The geometry of the picture contains the sizes of the look.</remarks>
    [GeneratedAttachedProperty]
    public static partial ShapeStyle? GetStyle(GeometryView view);

    private static void OnStyleChanged(GeometryView view, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.GetNewValue<ShapeStyle?>() is not { } style)
        {
            return;
        }

        view.SurfaceOpacity = 1 - style.TransparencyPercent / 100d;
        view.SurfaceColor = FindColor(ShapePart.Surface);
        // The edges of the box around a surface with too many triangles have the color of its mesh
        view.EdgeColor = FindColor(FindPart(ShapePart.Edges) is null ? ShapePart.Mesh : ShapePart.Edges);
        view.MeshColor = FindColor(ShapePart.Mesh);
        view.NormalColor = FindColor(ShapePart.Normals);
        view.AxisColor = FindColor(ShapePart.Axes);
        view.CurveColor = FindColor(ShapePart.Curve);
        view.DirectionColor = FindColor(ShapePart.Direction);
        view.XAxisColor = FindColor(ShapePart.XAxis);
        view.YAxisColor = FindColor(ShapePart.YAxis);
        view.ZAxisColor = FindColor(ShapePart.ZAxis);
        view.ArePlanesVisible = FindPart(ShapePart.Planes) is not { IsVisible: false };

        ShapePartStyle? FindPart(ShapePart part) => style.Parts?.FirstOrDefault(partStyle => partStyle.Part == part);

        Color? FindColor(ShapePart part)
        {
            var partStyle = FindPart(part);

            return partStyle is not { IsVisible: false } && Color.TryParse(partStyle?.Color ?? style.Color, out var color) ? color : null;
        }
    }
}

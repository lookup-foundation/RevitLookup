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

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Calculates the shades of the sides of a shape.
/// </summary>
internal static class ShapeLight
{
    /// <summary>
    ///     The tone of the darkest visible side of a box in relation to its top.
    /// </summary>
    public const double DarkestTone = 0.675;

    private const double MiddleTone = 0.65;
    private const double ToneRange = 0.35;

    /// <summary>
    ///     Gets the unit vector to the viewer of an axonometric drawing.
    /// </summary>
    public static Vector3D ViewerDirection { get; } = Vector3D.Normalize(new Vector3D(1, -1, 1));

    /// <summary>
    ///     Gets the unit vector to the light.
    /// </summary>
    /// <remarks>
    ///     With this direction, the tones of the three visible sides of a box have equal steps.
    ///     The contrast between two neighboring sides of a solid with the default color is at least 1.25:1 in both themes.
    /// </remarks>
    private static Vector3D LightDirection { get; } = Vector3D.Normalize(new Vector3D(0, -1, 2));

    /// <summary>
    ///     Gets the tone of a triangle.
    /// </summary>
    /// <param name="first">The first corner.</param>
    /// <param name="second">The second corner.</param>
    /// <param name="third">The third corner.</param>
    /// <returns>The part of the color from 0.3 to 1.</returns>
    /// <remarks>Matplotlib has the same range: https://github.com/matplotlib/matplotlib/blob/a009fbaf219d507a24a1c1d4050db7eac876761b/lib/mpl_toolkits/mplot3d/art3d.py#L1740</remarks>
    public static double GetTone(Vector3D first, Vector3D second, Vector3D third)
    {
        var normal = (second - first).Cross(third - first);
        var length = normal.Length;
        if (length == 0)
        {
            return MiddleTone;
        }

        // Both sides of a triangle have the same tone
        var direction = Vector3D.Dot(normal, ViewerDirection) < 0 ? -1 : 1;

        return MiddleTone + ToneRange * direction * Vector3D.Dot(normal, LightDirection) / length;
    }

    /// <summary>
    ///     Creates a shade of a color.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <param name="tone">The part of the color from 0 to 1.</param>
    /// <returns>The shade.</returns>
    public static Color Shade(Color color, double tone)
    {
        return Color.FromRgb((byte)Math.Round(color.R * tone), (byte)Math.Round(color.G * tone), (byte)Math.Round(color.B * tone));
    }
}

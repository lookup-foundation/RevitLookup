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

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Determines whether a surface covers a line, and whether the line is the outline of the drawing.
/// </summary>
internal enum LineVisibility
{
    /// <summary>
    ///     A surface is in front of the line.
    /// </summary>
    Hidden,

    /// <summary>
    ///     The line is in front of the surfaces, and both its sides are surfaces.
    /// </summary>
    Inner,

    /// <summary>
    ///     The line is in front of the surfaces, and one of its sides is the background.
    /// </summary>
    Outer
}

/// <summary>
///     Represents a part of a line with one visibility.
/// </summary>
/// <param name="Visibility">The visibility.</param>
/// <param name="Points">The points of the part.</param>
internal sealed record LinePart(LineVisibility Visibility, List<Point> Points);

/// <summary>
///     Splits the lines of a drawing at the borders of the surfaces.
/// </summary>
/// <param name="raster">The surfaces.</param>
internal sealed class LineSplitter(SurfaceRaster raster)
{
    /// <summary>
    ///     The distance between the line and the places beside it.
    /// </summary>
    private const double SideDistance = 1;

    /// <summary>
    ///     The depth by which a surface at a line can be nearer than the line.
    /// </summary>
    /// <remarks>A side of a box is nearer by the square root of 2 at a distance of 1, and a sample of the raster adds its size.</remarks>
    private const double DepthTolerance = 2;

    /// <summary>
    ///     Splits a line.
    /// </summary>
    /// <param name="line">The points of the line with their depths.</param>
    /// <returns>The parts from the start to the end.</returns>
    public List<LinePart> Split(IReadOnlyList<Vector3D> line)
    {
        var parts = new List<LinePart>();

        for (var index = 1; index < line.Count; index++)
        {
            var start = line[index - 1];
            var stepCount = Math.Max((int)Math.Ceiling(Point.Distance(start.ToPoint(), line[index].ToPoint())), 1);
            var step = (line[index] - start) * (1d / stepCount);

            for (var number = 0; number < stepCount; number++)
            {
                var place = start + step * number;
                var visibility = GetVisibility(place + step * 0.5, step);

                if (parts is not [.., var part])
                {
                    parts.Add(new LinePart(visibility, [place.ToPoint()]));
                }
                else if (part.Visibility != visibility)
                {
                    if (number > 0)
                    {
                        part.Points.Add(place.ToPoint());
                    }

                    parts.Add(new LinePart(visibility, [place.ToPoint()]));
                }
            }

            parts[^1].Points.Add(line[index].ToPoint());
        }

        return parts;
    }

    /// <summary>
    ///     Gets the visibility of a line at a place.
    /// </summary>
    /// <param name="place">The place with its depth.</param>
    /// <param name="direction">The direction of the line.</param>
    /// <returns>The visibility.</returns>
    public LineVisibility GetVisibility(Vector3D place, Vector3D direction)
    {
        var length = Point.Distance(default, direction.ToPoint());
        var (sideX, sideY) = length > 0 ? (-direction.Y / length * SideDistance, direction.X / length * SideDistance) : (SideDistance, 0);
        var left = raster.GetDepth(place.X - sideX, place.Y - sideY);
        var right = raster.GetDepth(place.X + sideX, place.Y + sideY);

        if (Math.Min(raster.GetDepth(place.X, place.Y), Math.Min(left, right)) > place.Z + DepthTolerance)
        {
            return LineVisibility.Hidden;
        }

        return double.IsNegativeInfinity(left) || double.IsNegativeInfinity(right) ? LineVisibility.Outer : LineVisibility.Inner;
    }
}

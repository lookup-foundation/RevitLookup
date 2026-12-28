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
///     Draws arrows whose head is visible for each direction.
/// </summary>
internal static class ArrowExtensions
{
    /// <summary>
    ///     The width of a head in relation to the shaft.
    /// </summary>
    /// <remarks>The relation of the arrow gizmo in Blender: https://github.com/blender/blender/blob/45324fd617914d5028c9e77fe10d6afde674e039/source/blender/editors/gizmo_library/gizmo_types/arrow3d_gizmo.cc#L282</remarks>
    private const double HeadWidth = 4;

    /// <summary>
    ///     The length of a head in relation to the shaft.
    /// </summary>
    /// <remarks>A head has 1.25 of its width in three.js: https://github.com/mrdoob/three.js/blob/74c9b6068acce9a05a1e02e746b192bc0604c40f/examples/jsm/controls/TransformControls.js#L1280</remarks>
    private const double HeadLength = 1.25 * HeadWidth;

    /// <summary>
    ///     The part of a head in front of the end of its shaft.
    /// </summary>
    /// <remarks>The relation of the default arrow in Matplotlib: https://matplotlib.org/stable/api/_as_gen/matplotlib.pyplot.quiver.html</remarks>
    private const double NotchShare = 0.9;

    /// <summary>
    ///     The part of an arrow that its head occupies.
    /// </summary>
    /// <remarks>The relation of the default arrow in VTK: https://vtk.org/doc/nightly/html/classvtkArrowSource.html</remarks>
    private const double HeadShare = 0.35;

    /// <summary>
    ///     The ratio between two neighboring widths of lines.
    /// </summary>
    /// <remarks>ISO 128-2:2022, 5.1.</remarks>
    public const double WidthRatio = 1.4;

    /// <summary>
    ///     The thickness of the shaft of a vector, which is the next width after a wide line.
    /// </summary>
    public const double VectorThickness = 2 * WidthRatio;

    /// <summary>
    ///     The radius of the origin of a vector.
    /// </summary>
    public const double OriginRadius = VectorThickness;

    private static readonly IBrush ShadeBrush = new SolidColorBrush(Colors.Black, 1 - ShapeLight.DarkestTone).ToImmutable();

    extension(DrawingContext context)
    {
        /// <summary>
        ///     Draws an arrow.
        /// </summary>
        /// <param name="brush">The brush.</param>
        /// <param name="start">The start.</param>
        /// <param name="end">The tip of the head.</param>
        /// <param name="thickness">The thickness of the shaft.</param>
        /// <param name="isTowardViewer"><see langword="true" /> if the arrow points to the viewer; <see langword="false" /> if it points away.</param>
        /// <remarks>An arrow that is shorter than its head is a circle with a dot or with a cross, as a vector that is perpendicular to a drawing.</remarks>
        public void DrawArrow(IBrush? brush, Point start, Point end, double thickness, bool isTowardViewer)
        {
            var length = Point.Distance(start, end);
            if (length < HeadLength * thickness)
            {
                context.DrawPerpendicularArrow(brush, start, thickness, isTowardViewer);
                return;
            }

            var direction = (end - start) / length;
            context.DrawLine(new Pen(brush, thickness, lineCap: PenLineCap.Round), start, end - direction * (HeadLength * NotchShare * thickness));
            context.DrawArrowHead(brush, end, direction, thickness);
        }

        /// <summary>
        ///     Draws the head of an arrow.
        /// </summary>
        /// <param name="brush">The brush.</param>
        /// <param name="tip">The tip.</param>
        /// <param name="direction">The unit vector of the arrow.</param>
        /// <param name="thickness">The thickness of the shaft.</param>
        public void DrawArrowHead(IBrush? brush, Point tip, Point direction, double thickness)
        {
            var side = new Point(-direction.Y, direction.X) * (HeadWidth / 2 * thickness);
            var foot = tip - direction * (HeadLength * thickness);
            var notch = tip - direction * (HeadLength * NotchShare * thickness);

            // The light comes from above and from the left
            var isSideShaded = side.X + side.Y > 0;

            context.DrawGeometry(brush, pen: null, new PolylineGeometry([tip, foot + side, notch, foot - side], isFilled: true));
            context.DrawGeometry(ShadeBrush, pen: null, new PolylineGeometry([tip, isSideShaded ? foot + side : foot - side, notch], isFilled: true));
        }

        /// <summary>
        ///     Draws the head of an arrow on a line.
        /// </summary>
        /// <param name="brush">The brush.</param>
        /// <param name="center">The middle of the head.</param>
        /// <param name="direction">The direction of the line.</param>
        /// <param name="thickness">The thickness of a shaft for the head.</param>
        /// <param name="isTowardViewer"><see langword="true" /> if the line points to the viewer; <see langword="false" /> if it points away.</param>
        public void DrawDirection(IBrush? brush, Point center, Point direction, double thickness, bool isTowardViewer)
        {
            var length = Point.Distance(default, direction);
            if (length == 0)
            {
                context.DrawPerpendicularArrow(brush, center, thickness, isTowardViewer);
                return;
            }

            context.DrawArrowHead(brush, center + direction / length * (HeadLength / 2 * thickness), direction / length, thickness);
        }

        private void DrawPerpendicularArrow(IBrush? brush, Point center, double thickness, bool isTowardViewer)
        {
            var radius = HeadLength / 2 * thickness;
            var pen = new Pen(brush, thickness / WidthRatio);
            context.DrawEllipse(brush: null, pen, center, radius, radius);

            if (isTowardViewer)
            {
                context.DrawEllipse(brush, pen: null, center, thickness, thickness);
                return;
            }

            var corner = radius * Math.Sqrt(0.5);
            context.DrawLine(pen, center + new Point(-corner, -corner), center + new Point(corner, corner));
            context.DrawLine(pen, center + new Point(-corner, corner), center + new Point(corner, -corner));
        }
    }

    /// <summary>
    ///     Gets the length of a head.
    /// </summary>
    /// <param name="thickness">The thickness of the shaft.</param>
    /// <returns>The length.</returns>
    public static double GetHeadLength(double thickness)
    {
        return HeadLength * thickness;
    }

    /// <summary>
    ///     Gets the length of the shortest line that has a head in its middle.
    /// </summary>
    /// <param name="thickness">The thickness of a shaft for the head.</param>
    /// <returns>The length, which is twice the length of the head.</returns>
    public static double GetMinLineLength(double thickness)
    {
        return 2 * GetHeadLength(thickness);
    }

    /// <summary>
    ///     Gets the length of an arrow that shows only a direction.
    /// </summary>
    /// <param name="thickness">The thickness of the shaft.</param>
    /// <returns>The length.</returns>
    public static double GetArrowLength(double thickness)
    {
        return HeadLength * thickness / HeadShare;
    }
}

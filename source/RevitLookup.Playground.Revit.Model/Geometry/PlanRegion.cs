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

namespace RevitLookup.Playground.Revit.Model.Geometry;

/// <summary>
///     Represents a flat figure with openings, for example the plan of a floor or the section of a beam.
/// </summary>
/// <param name="Outline">The counterclockwise loop around the figure.</param>
public sealed record PlanRegion(IReadOnlyList<PlanCurve> Outline)
{
    /// <summary>
    ///     The number of the digits after the point that distinguish two coordinates in meters.
    /// </summary>
    private const int CoordinateDigits = 9;

    /// <summary>
    ///     Gets or initializes the clockwise loops around the openings.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<PlanCurve>> Openings { get; init; } = [];

    /// <summary>
    ///     Gets the outline and the openings.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<PlanCurve>> Loops => [Outline, .. Openings];

    /// <summary>
    ///     Gets the area without the openings in square meters.
    /// </summary>
    public double Area => Loops.Sum(static loop => loop.Sum(static curve => curve.SignedArea));

    /// <summary>
    ///     Gets the length of the outline and of the openings in meters.
    /// </summary>
    public double Perimeter => Loops.Sum(static loop => loop.Sum(static curve => curve.Length));

    /// <summary>
    ///     Creates a polygon.
    /// </summary>
    /// <param name="corners">The corners in the counterclockwise order.</param>
    /// <returns>The figure.</returns>
    public static PlanRegion CreatePolygon(params IReadOnlyList<PlanPoint> corners)
    {
        return new PlanRegion(CreateLoop(corners));
    }

    /// <summary>
    ///     Creates a rectangle with a corner at the origin.
    /// </summary>
    /// <param name="width">The size along the X axis.</param>
    /// <param name="depth">The size along the Y axis.</param>
    /// <returns>The figure.</returns>
    public static PlanRegion CreateRectangle(double width, double depth)
    {
        return CreatePolygon(new PlanPoint(0, 0), new PlanPoint(width, 0), new PlanPoint(width, depth), new PlanPoint(0, depth));
    }

    /// <summary>
    ///     Creates a circle with its center at the origin.
    /// </summary>
    /// <param name="diameter">The diameter.</param>
    /// <returns>The figure. The outline consists of two arcs, as in the solids of Revit.</returns>
    public static PlanRegion CreateCircle(double diameter)
    {
        var center = new PlanPoint(0, 0);

        return new PlanRegion([new PlanArc(center, diameter / 2, 0, Math.PI), new PlanArc(center, diameter / 2, Math.PI, Math.PI)]);
    }

    /// <summary>
    ///     Cuts a rectangle out of the figure.
    /// </summary>
    /// <param name="corner">The corner with the smallest coordinates.</param>
    /// <param name="width">The size along the X axis.</param>
    /// <param name="depth">The size along the Y axis.</param>
    /// <returns>The figure with the opening.</returns>
    public PlanRegion Cut(PlanPoint corner, double width, double depth)
    {
        return this with { Openings = [.. Openings, CreateLoop([corner, corner with { Y = corner.Y + depth }, new PlanPoint(corner.X + width, corner.Y + depth), corner with { X = corner.X + width }])] };
    }

    /// <summary>
    ///     Moves the figure.
    /// </summary>
    /// <param name="transform">The transformation.</param>
    /// <returns>The moved figure.</returns>
    public PlanRegion Move(PlanTransform transform)
    {
        return new PlanRegion(MoveLoop(Outline)) { Openings = [.. Openings.Select(MoveLoop)] };

        IReadOnlyList<PlanCurve> MoveLoop(IReadOnlyList<PlanCurve> loop)
        {
            return [.. loop.Select(curve => curve.Move(transform))];
        }
    }

    /// <summary>
    ///     Determines whether a point is inside the figure.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns><see langword="true" /> if a ray from the point crosses the loops an odd number of times; otherwise, <see langword="false" />.</returns>
    public bool Contains(PlanPoint point)
    {
        return Loops
            .SelectMany(static loop => loop)
            .Select(static curve => curve.Points)
            .SelectMany(static points => points.Zip(points.Skip(1)))
            .Count(line => line.First.Y > point.Y != line.Second.Y > point.Y && point.X < double.Lerp(line.First.X, line.Second.X, (point.Y - line.First.Y) / (line.Second.Y - line.First.Y))) % 2 == 1;
    }

    /// <summary>
    ///     Divides the figure into triangles.
    /// </summary>
    /// <returns>Three counterclockwise points for each triangle.</returns>
    /// <remarks>
    ///     The lines through the points of the loops divide the figure into trapezoids, and each trapezoid consists of two triangles.
    ///     The lines are perpendicular to the first straight side: a rectangle consists of one trapezoid at each angle.
    /// </remarks>
    public IReadOnlyList<PlanPoint> Triangulate()
    {
        var angle = Outline.OfType<PlanLine>().FirstOrDefault() is { } side ? Math.Atan2(side.End.Y - side.Start.Y, side.End.X - side.Start.X) : 0;
        var rotation = new PlanTransform(-angle, 0, 0);
        var inverseRotation = new PlanTransform(angle, 0, 0);
        var corners = new Dictionary<PlanPoint, PlanPoint>();

        var lines = Loops.SelectMany(static loop => loop)
            .Select(curve => curve.Points.Select(Rotate).ToArray())
            .SelectMany(static points => points.Zip(points.Skip(1)))
            .Select(static line => line.First.X <= line.Second.X ? line : (First: line.Second, Second: line.First))
            .Where(static line => line.First.X < line.Second.X)
            .ToArray();

        var positions = lines.SelectMany(static line => new[] { line.First.X, line.Second.X }).Distinct().Order().ToArray();
        var triangles = new List<PlanPoint>();
        foreach (var (left, right) in positions.Zip(positions.Skip(1)))
        {
            var sides = lines
                .Where(line => line.First.X <= left && line.Second.X >= right)
                .Select(line => (Left: new PlanPoint(left, GetHeight(line, left)), Right: new PlanPoint(right, GetHeight(line, right))))
                .OrderBy(static side => side.Left.Y + side.Right.Y);

            foreach (var pair in sides.Chunk(2))
            {
                var (lower, upper) = (pair[0], pair[1]);
                if (upper.Right.Y > lower.Right.Y)
                {
                    triangles.AddRange([lower.Left, lower.Right, upper.Right]);
                }

                if (upper.Left.Y > lower.Left.Y)
                {
                    triangles.AddRange([lower.Left, upper.Right, upper.Left]);
                }
            }
        }

        return [.. triangles.Select(point => corners.TryGetValue(point, out var corner) ? corner : inverseRotation.Apply(point))];

        PlanPoint Rotate(PlanPoint corner)
        {
            var point = Round(rotation.Apply(corner));
            corners[point] = corner;

            return point;
        }
    }

    private static PlanCurve[] CreateLoop(IReadOnlyList<PlanPoint> corners)
    {
        return corners.Select((corner, index) => new PlanLine(corner, corners[(index + 1) % corners.Count])).ToArray<PlanCurve>();
    }

    private static PlanPoint Round(PlanPoint point)
    {
        return new PlanPoint(Math.Round(point.X, CoordinateDigits), Math.Round(point.Y, CoordinateDigits));
    }

    private static double GetHeight((PlanPoint First, PlanPoint Second) line, double position)
    {
        return double.Lerp(line.First.Y, line.Second.Y, (position - line.First.X) / (line.Second.X - line.First.X));
    }
}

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
///     Represents a curve of a plan or of a section.
/// </summary>
public closed record PlanCurve
{
    /// <summary>
    ///     Gets the start of the curve.
    /// </summary>
    public abstract PlanPoint Start { get; }

    /// <summary>
    ///     Gets the length in meters.
    /// </summary>
    public abstract double Length { get; }

    /// <summary>
    ///     Gets the part of the area that the curve adds to a closed loop, in square meters.
    /// </summary>
    /// <remarks>The parts of a counterclockwise loop have the sum of its area. The sum of a clockwise loop is negative.</remarks>
    public abstract double SignedArea { get; }

    /// <summary>
    ///     Gets the points of the curve from its start to its end.
    /// </summary>
    public abstract IReadOnlyList<PlanPoint> Points { get; }

    /// <summary>
    ///     Moves the curve.
    /// </summary>
    /// <param name="transform">The transformation.</param>
    /// <returns>The moved curve.</returns>
    public abstract PlanCurve Move(PlanTransform transform);

    /// <summary>
    ///     Creates the same curve in the opposite direction.
    /// </summary>
    /// <returns>The curve.</returns>
    public abstract PlanCurve Reverse();
}

/// <summary>
///     Represents a line.
/// </summary>
/// <param name="Start">The start of the line.</param>
/// <param name="End">The end of the line.</param>
internal sealed record PlanLine(PlanPoint Start, PlanPoint End) : PlanCurve
{
    /// <inheritdoc />
    public override PlanPoint Start { get; } = Start;

    /// <inheritdoc />
    public override double Length => double.Hypot(End.X - Start.X, End.Y - Start.Y);

    /// <inheritdoc />
    public override double SignedArea => (Start.X * End.Y - End.X * Start.Y) / 2;

    /// <inheritdoc />
    public override IReadOnlyList<PlanPoint> Points => [Start, End];

    /// <inheritdoc />
    public override PlanCurve Move(PlanTransform transform)
    {
        return new PlanLine(transform.Apply(Start), transform.Apply(End));
    }

    /// <inheritdoc />
    public override PlanCurve Reverse()
    {
        return new PlanLine(End, Start);
    }
}

/// <summary>
///     Represents an arc of a circle.
/// </summary>
/// <param name="Center">The center of the circle.</param>
/// <param name="Radius">The radius in meters.</param>
/// <param name="StartAngle">The angle of the start in radians.</param>
/// <param name="SweepAngle">The angle between the start and the end in radians. The angle of a clockwise arc is negative.</param>
internal sealed record PlanArc(PlanPoint Center, double Radius, double StartAngle, double SweepAngle) : PlanCurve
{
    /// <summary>
    ///     The number of the lines that replace a complete circle in a drawing.
    /// </summary>
    /// <remarks>The <see href="https://threejs.org/docs/#api/en/geometries/CircleGeometry">circle of three.js</see> has the same number by default.</remarks>
    private const int CircleLineCount = 32;

    /// <inheritdoc />
    public override PlanPoint Start => GetPoint(StartAngle);

    /// <inheritdoc />
    public override double Length => Radius * Math.Abs(SweepAngle);

    /// <inheritdoc />
    public override double SignedArea
    {
        get
        {
            var endAngle = StartAngle + SweepAngle;

            return Radius * (Radius * SweepAngle + Center.X * (Math.Sin(endAngle) - Math.Sin(StartAngle)) - Center.Y * (Math.Cos(endAngle) - Math.Cos(StartAngle))) / 2;
        }
    }

    /// <inheritdoc />
    public override IReadOnlyList<PlanPoint> Points
    {
        get
        {
            var lineCount = Math.Max(1, (int)Math.Ceiling(Math.Round(Math.Abs(SweepAngle) / Math.Tau * CircleLineCount, 9)));

            return [.. Enumerable.Range(0, lineCount + 1).Select(index => GetPoint(StartAngle + SweepAngle * index / lineCount))];
        }
    }

    /// <inheritdoc />
    public override PlanCurve Move(PlanTransform transform)
    {
        return this with { Center = transform.Apply(Center), StartAngle = StartAngle + transform.Angle };
    }

    /// <inheritdoc />
    public override PlanCurve Reverse()
    {
        return this with { StartAngle = StartAngle + SweepAngle, SweepAngle = -SweepAngle };
    }

    private PlanPoint GetPoint(double angle)
    {
        return new PlanPoint(Center.X + Radius * Math.Cos(angle), Center.Y + Radius * Math.Sin(angle));
    }
}

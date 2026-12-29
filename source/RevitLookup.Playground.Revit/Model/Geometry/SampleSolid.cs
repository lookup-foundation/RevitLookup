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
///     Represents a solid with the same section along its length.
/// </summary>
/// <param name="Section">The section.</param>
/// <param name="Frame">The place of the section.</param>
/// <param name="Length">The size in the direction of the frame, in meters.</param>
internal sealed record SampleSolid(PlanRegion Section, SolidFrame Frame, double Length)
{
    /// <summary>
    ///     Gets the volume in cubic meters.
    /// </summary>
    public double Volume => Section.Area * Length;

    /// <summary>
    ///     Gets the area of all faces in square meters.
    /// </summary>
    public double SurfaceArea => 2 * Section.Area + Section.Perimeter * Length;

    /// <summary>
    ///     Gets the box around the solid.
    /// </summary>
    public ElementBox Box => ElementBox.Create([.. Section.Outline.SelectMany(static curve => curve.Points).SelectMany(point => new[] { Frame.Place(point), Frame.Place(point, Length) })]);

    /// <summary>
    ///     Gets the center of the mass.
    /// </summary>
    public SpacePoint Centroid
    {
        get
        {
            var (x, y, area) = (0d, 0d, 0d);
            foreach (var triangle in Section.Triangulate().Chunk(3))
            {
                var triangleArea = ((triangle[1].X - triangle[0].X) * (triangle[2].Y - triangle[0].Y) - (triangle[2].X - triangle[0].X) * (triangle[1].Y - triangle[0].Y)) / 2;
                x += triangle.Average(static point => point.X) * triangleArea;
                y += triangle.Average(static point => point.Y) * triangleArea;
                area += triangleArea;
            }

            return Frame.Place(new PlanPoint(x / area, y / area), Length / 2);
        }
    }

    /// <summary>
    ///     Gets or initializes the names of the first sides, or an empty list if the sides have only numbers.
    /// </summary>
    public IReadOnlyList<string> SideNames { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the names of the faces at the start and at the end.
    /// </summary>
    public (string Start, string End) EndNames { get; init; } = ("Bottom", "Top");

    /// <summary>
    ///     Gets the face at the start of the solid.
    /// </summary>
    public SolidFace StartFace => CreateEnd(EndNames.Start, isEnd: false);

    /// <summary>
    ///     Gets the face at the end of the solid.
    /// </summary>
    public SolidFace EndFace => CreateEnd(EndNames.End, isEnd: true);

    /// <summary>
    ///     Gets the faces between the start and the end, one for each curve of the section.
    /// </summary>
    public IReadOnlyList<SolidFace> SideFaces => [.. Section.Loops.SelectMany(static loop => loop).Select(CreateSide)];

    /// <summary>
    ///     Gets all faces.
    /// </summary>
    public IReadOnlyList<SolidFace> Faces => [.. SideFaces, StartFace, EndFace];

    /// <summary>
    ///     Gets all edges.
    /// </summary>
    public IReadOnlyList<SpaceCurve> Edges
    {
        get
        {
            var curves = Section.Loops.SelectMany(static loop => loop).ToArray();

            return
            [
                .. curves.Select(curve => Frame.Place(curve)),
                .. curves.Select(curve => Frame.Place(curve, Length)),
                .. curves.Select(curve => CreateSideLine(curve.Start))
            ];
        }
    }

    private SolidFace CreateSide(PlanCurve curve, int index)
    {
        var start = Frame.Place(curve);
        var end = Frame.Place(curve, Length);

        return new SolidFace
        {
            Name = index < SideNames.Count ? SideNames[index] : $"Side {index + 1}",
            Area = curve.Length * Length,
            XVector = (start.Points[1] - start.Start).Normalize(),
            YVector = Frame.Direction,
            Loops = [[start, CreateSideLine(curve.Points[^1]), end.Reverse(), CreateSideLine(curve.Start).Reverse()]],
            Triangles = CreateCells(start.Points, end.Points),
            Circle = start.Circle
        };
    }

    private SolidFace CreateEnd(string name, bool isEnd)
    {
        var distance = isEnd ? Length : 0;
        var triangles = Section.Triangulate().Select(point => Frame.Place(point, distance)).ToArray();
        if (!isEnd)
        {
            // The face looks in the opposite direction
            Array.Reverse(triangles);
        }

        return new SolidFace
        {
            Name = name,
            Area = Section.Area,
            XVector = isEnd ? Frame.XAxis : Frame.YAxis,
            YVector = isEnd ? Frame.YAxis : Frame.XAxis,
            Loops = [.. Section.Loops.Select(loop => (IReadOnlyList<SpaceCurve>)[.. loop.Select(curve => Frame.Place(curve, distance))])],
            Triangles = triangles
        };
    }

    private SpaceCurve CreateSideLine(PlanPoint point)
    {
        return SpaceCurve.CreateLine(Frame.Place(point), Frame.Place(point, Length), Length);
    }

    /// <summary>
    ///     Divides the area between two parallel curves into cells of two triangles.
    /// </summary>
    private static IReadOnlyList<SpacePoint> CreateCells(IReadOnlyList<SpacePoint> start, IReadOnlyList<SpacePoint> end)
    {
        return [.. Enumerable.Range(0, start.Count - 1).SelectMany(index => new[] { start[index], start[index + 1], end[index + 1], start[index], end[index + 1], end[index] })];
    }
}

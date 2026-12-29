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

namespace RevitLookup.Backend.Geometry.Shapes;

/// <summary>
///     Collects the lines of a layer.
/// </summary>
/// <param name="vertexCount">The number of the points of all lines.</param>
/// <param name="lineCount">The number of the lines.</param>
internal sealed class LineBuilder(int vertexCount, int lineCount)
{
    /// <summary>
    ///     The number of the points of an arrow.
    /// </summary>
    public const int ArrowVertexCount = 4;

    /// <summary>
    ///     The number of the lines of an arrow.
    /// </summary>
    public const int ArrowLineCount = 3;

    /// <summary>
    ///     The largest length of the head of an arrow in feet. The width of the head is the same.
    /// </summary>
    public const double MaxArrowHeadSize = 0.2;

    private readonly int[] _indices = new int[lineCount * 2];
    private readonly ModelVector[] _vertices = new ModelVector[vertexCount];
    private int _indexCount;
    private int _vertexCount;

    /// <summary>
    ///     Creates the lines of several arrows.
    /// </summary>
    /// <param name="arrows">The arrows.</param>
    /// <returns>The lines.</returns>
    public static LayerGeometry CreateArrows(params Arrow[] arrows)
    {
        var builder = new LineBuilder(arrows.Length * ArrowVertexCount, arrows.Length * ArrowLineCount);
        foreach (var arrow in arrows)
        {
            builder.AddArrow(arrow);
        }

        return builder.ToGeometry();
    }

    /// <summary>
    ///     Adds an arrow with its head.
    /// </summary>
    /// <param name="arrow">The arrow.</param>
    public void AddArrow(Arrow arrow)
    {
        var (origin, direction, length) = arrow;
        var headSize = Math.Min(length, 1) * MaxArrowHeadSize;
        var end = origin + direction * length;
        var headBase = end - direction * headSize;
        var headBasis = Math.Abs(Math.Abs(direction.Z) - 1) < ModelVector.Tolerance ? ModelVector.BasisY : ModelVector.BasisZ;
        var headSide = direction.Cross(headBasis).Normalize() * (headSize * 0.5);

        var start = _vertexCount;
        _vertices[start] = origin;
        _vertices[start + 1] = end;
        _vertices[start + 2] = headBase + headSide;
        _vertices[start + 3] = headBase - headSide;
        _vertexCount += ArrowVertexCount;

        AddLine(start, start + 1);
        AddLine(start + 1, start + 2);
        AddLine(start + 1, start + 3);
    }

    /// <summary>
    ///     Adds the lines between the neighboring points.
    /// </summary>
    /// <param name="points">The points.</param>
    public void AddPolyline(ModelVector[] points)
    {
        for (var i = 0; i < points.Length; i++)
        {
            if (i > 0)
            {
                AddLine(_vertexCount - 1, _vertexCount);
            }

            _vertices[_vertexCount++] = points[i];
        }
    }

    /// <summary>
    ///     Returns the collected lines.
    /// </summary>
    /// <returns>The lines.</returns>
    public LayerGeometry ToGeometry()
    {
        return new LayerGeometry(_vertices, _indices);
    }

    private void AddLine(int start, int end)
    {
        _indices[_indexCount++] = start;
        _indices[_indexCount++] = end;
    }
}

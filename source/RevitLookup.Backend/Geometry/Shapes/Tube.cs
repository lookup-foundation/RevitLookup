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
///     Represents a tube along the points of a curve.
/// </summary>
internal sealed class Tube
{
    private readonly int _ringCount;
    private readonly int _sideCount;
    private readonly ModelVector[] _vertices;

    /// <summary>
    ///     Initializes a new instance of the <see cref="Tube" /> class.
    /// </summary>
    /// <param name="points">Two or more points along the curve.</param>
    /// <param name="diameter">The diameter of the tube.</param>
    public Tube(ModelVector[] points, double diameter)
    {
        var radius = diameter / 2;

        _ringCount = points.Length;
        _sideCount = Interpolation.GetTubeSideCount(radius);
        _vertices = new ModelVector[_ringCount * _sideCount];

        for (var i = 0; i < points.Length; i++)
        {
            var previous = points[Math.Max(i - 1, 0)];
            var next = points[Math.Min(i + 1, points.Length - 1)];
            WriteRing(i * _sideCount, points[i], (next - previous).Normalize(), radius);
        }
    }

    /// <summary>
    ///     Creates the surface of the tube.
    /// </summary>
    /// <returns>The triangles, two for each side between two points of the curve.</returns>
    public LayerGeometry CreateSurface()
    {
        var indices = new int[(_ringCount - 1) * _sideCount * 6];
        var index = 0;

        for (var ring = 0; ring < _ringCount - 1; ring++)
        {
            for (var side = 0; side < _sideCount; side++)
            {
                var (start, nextStart, nextEnd, end) = GetCorners(ring, side);

                indices[index++] = start;
                indices[index++] = nextStart;
                indices[index++] = nextEnd;

                indices[index++] = nextEnd;
                indices[index++] = end;
                indices[index++] = start;
            }
        }

        return new LayerGeometry(_vertices, indices);
    }

    /// <summary>
    ///     Creates the lines on the surface of the tube.
    /// </summary>
    /// <returns>The lines around each side between two points of the curve.</returns>
    public LayerGeometry CreateLines()
    {
        var indices = new int[(_ringCount - 1) * _sideCount * 8];
        var index = 0;

        for (var ring = 0; ring < _ringCount - 1; ring++)
        {
            for (var side = 0; side < _sideCount; side++)
            {
                var (start, nextStart, nextEnd, end) = GetCorners(ring, side);

                indices[index++] = start;
                indices[index++] = nextStart;
                indices[index++] = nextStart;
                indices[index++] = nextEnd;
                indices[index++] = nextEnd;
                indices[index++] = end;
                indices[index++] = end;
                indices[index++] = start;
            }
        }

        return new LayerGeometry(_vertices, indices);
    }

    private (int Start, int NextStart, int NextEnd, int End) GetCorners(int ring, int side)
    {
        var ringStart = ring * _sideCount;
        var nextSide = (side + 1) % _sideCount;

        return (ringStart + side, ringStart + _sideCount + side, ringStart + _sideCount + nextSide, ringStart + nextSide);
    }

    private void WriteRing(int start, ModelVector center, ModelVector normal, double radius)
    {
        var xDirection = normal.Cross(ModelVector.BasisZ).Normalize() * radius;
        if (xDirection.IsZero)
        {
            xDirection = normal.Cross(ModelVector.BasisX).Normalize() * radius;
        }

        var yDirection = normal.Cross(xDirection).Normalize() * radius;

        for (var side = 0; side < _sideCount; side++)
        {
            var angle = 2 * Math.PI * side / _sideCount;
            _vertices[start + side] = center + xDirection * Math.Cos(angle) + yDirection * Math.Sin(angle);
        }
    }
}

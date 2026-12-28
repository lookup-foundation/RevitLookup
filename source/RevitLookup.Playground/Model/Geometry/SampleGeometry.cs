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

using System.Globalization;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Model.Elements;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Geometry;

/// <summary>
///     Creates the objects of the geometry from the box of an element.
/// </summary>
internal static class SampleGeometry
{
    /// <summary>
    ///     The number of millimeters in the internal unit of Revit.
    /// </summary>
    public const double MillimetersInFoot = 304.8;

    private const double MetersInFoot = 0.3048;

    /// <summary>
    ///     The difference of the length of a direction from 1.
    /// </summary>
    /// <remarks>The method <c>XYZ.IsZeroLength</c> of the Revit API has this tolerance.</remarks>
    private const double DirectionTolerance = 1e-9;

    private static readonly string[] DetailLevels = ["coarse", "fine", "medium", "undefined"];

    /// <summary>
    ///     Converts a length to the internal unit of Revit.
    /// </summary>
    /// <param name="meters">The length in meters.</param>
    /// <returns>The length in feet.</returns>
    public static double ToFeet(double meters)
    {
        return Math.Round(meters / MetersInFoot, 10);
    }

    /// <summary>
    ///     Converts an area to the internal unit of Revit.
    /// </summary>
    /// <param name="squareMeters">The area in square meters.</param>
    /// <returns>The area in square feet.</returns>
    public static double ToSquareFeet(double squareMeters)
    {
        return Math.Round(squareMeters / (MetersInFoot * MetersInFoot), 10);
    }

    /// <summary>
    ///     Creates the location of an element along a line.
    /// </summary>
    /// <param name="footprint">The box of the element.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateLocationCurve(Footprint footprint)
    {
        return new SampleObject("Autodesk.Revit.DB.LocationCurve", "LocationCurve")
        {
            Values = memberName => memberName switch
            {
                "Curve" => CreateLine(footprint),
                "JoinType" => Enumeration("Miter"),
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates the location of an element at a point.
    /// </summary>
    /// <param name="footprint">The box of the element.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateLocationPoint(Footprint footprint)
    {
        return new SampleObject("Autodesk.Revit.DB.LocationPoint", "LocationPoint")
        {
            Values = memberName => memberName switch
            {
                "Point" => CreatePoint(footprint.X + footprint.Width / 2, footprint.Y + footprint.Depth / 2, footprint.Bottom),
                "Rotation" => footprint.IsHorizontal ? 0 : Math.Round(Math.PI / 2, 10),
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates the line in the middle of a box.
    /// </summary>
    /// <param name="footprint">The box.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateLine(Footprint footprint)
    {
        var length = Math.Max(footprint.Width, footprint.Depth);
        var start = footprint.IsHorizontal ? CreatePoint(footprint.X, footprint.Y + footprint.Depth / 2, footprint.Bottom) : CreatePoint(footprint.X + footprint.Width / 2, footprint.Y, footprint.Bottom);
        var end = footprint.IsHorizontal ? CreatePoint(footprint.X + length, footprint.Y + footprint.Depth / 2, footprint.Bottom) : CreatePoint(footprint.X + footprint.Width / 2, footprint.Y + length, footprint.Bottom);

        return new SampleObject("Autodesk.Revit.DB.Line", "Line")
        {
            Description = string.Create(CultureInfo.InvariantCulture, $"{length * 1000:0} mm"),
            Shape = SampleShape.CreateLine(footprint),
            Values = memberName => memberName switch
            {
                "Length" or "ApproximateLength" => ToFeet(length),
                "Direction" => CreateDirection(footprint),
                "Origin" => start,
                "GetEndPoint" => new SampleCollection(2, () => [CreatePointObject("Start", start), CreatePointObject("End", end)]) { Unit = "variants" },
                "Tessellate" => Collection([CreatePointObject(start.Text, start), CreatePointObject(end.Text, end)]),
                "IsBound" => true,
                "IsCyclic" or "IsClosed" => false,
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates a vertical face of a box.
    /// </summary>
    /// <param name="name">The name of the side.</param>
    /// <param name="footprint">The box.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateFace(string name, Footprint footprint)
    {
        var area = Math.Max(footprint.Width, footprint.Depth) * footprint.Height;

        return new SampleObject("Autodesk.Revit.DB.PlanarFace", name)
        {
            Description = string.Create(CultureInfo.InvariantCulture, $"{area:0.##} m²"),
            Shape = SampleShape.CreateFace(footprint),
            Values = memberName => memberName switch
            {
                "Area" => ToSquareFeet(area),
                "FaceNormal" => footprint.IsHorizontal ? Vector(0, -1, 0) : Vector(1, 0, 0),
                "XVector" => CreateDirection(footprint),
                "YVector" => Vector(0, 0, 1),
                "Origin" => CreatePoint(footprint.X, footprint.Y, footprint.Bottom),
                "Reference" => new SampleObject("Autodesk.Revit.DB.Reference", "Reference"),
                "GetEdgesAsCurveLoops" => Collection([CreateCurveLoop(footprint)]),
                "Triangulate" => CreateMesh(footprint),
                "IsTwoSided" => true,
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates the lower edge of a box.
    /// </summary>
    /// <param name="footprint">The box.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateEdge(Footprint footprint)
    {
        return new SampleObject("Autodesk.Revit.DB.Edge", "Edge")
        {
            Shape = SampleShape.CreateLine(footprint),
            Values = memberName => memberName switch
            {
                "ApproximateLength" => ToFeet(Math.Max(footprint.Width, footprint.Depth)),
                "AsCurve" => CreateLine(footprint),
                "Reference" => new SampleObject("Autodesk.Revit.DB.Reference", "Reference"),
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates the box around an element.
    /// </summary>
    /// <param name="name">The view of the box.</param>
    /// <param name="footprint">The box.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateBox(string name, Footprint footprint)
    {
        return new SampleObject("Autodesk.Revit.DB.BoundingBoxXYZ", name)
        {
            Description = string.Create(CultureInfo.InvariantCulture, $"{footprint.Width * 1000:0} x {footprint.Depth * 1000:0} x {footprint.Height * 1000:0} mm"),
            Shape = SampleShape.CreateBox(footprint),
            Values = memberName => memberName switch
            {
                "Min" => CreatePoint(footprint.X, footprint.Y, footprint.Bottom),
                "Max" => CreatePoint(footprint.X + footprint.Width, footprint.Y + footprint.Depth, footprint.Bottom + footprint.Height),
                "Centroid" => CreatePoint(footprint.X + footprint.Width / 2, footprint.Y + footprint.Depth / 2, footprint.Bottom + footprint.Height / 2),
                "Volume" => GetCubicFeet(footprint),
                "Enabled" => true,
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates the geometry of an element for each detail level.
    /// </summary>
    /// <param name="footprint">The box of the element.</param>
    /// <returns>The variants of the geometry.</returns>
    public static SampleCollection CreateGeometry(Footprint footprint)
    {
        string[] views = ["Active view", .. DetailLevels.Select(static detailLevel => $"Model, {detailLevel} detail level")];
        string[] names = [.. views, .. views.Select(static view => $"{view}, including non-visible objects")];

        return new SampleCollection(names.Length, () => names.Select(name => new SampleObject("Autodesk.Revit.DB.GeometryElement", name)
        {
            Description = "1 solid",
            Values = memberName => memberName switch
            {
                "GetEnumerator" => Collection([CreateSolid(footprint)]),
                "GetBoundingBox" => CreateBox("BoundingBoxXYZ", footprint),
                _ => null
            }
        })) { Unit = "variants" };
    }

    private static SampleObject CreateCurveLoop(Footprint footprint)
    {
        var length = Math.Max(footprint.Width, footprint.Depth);

        return new SampleObject("Autodesk.Revit.DB.CurveLoop", "CurveLoop")
        {
            Description = string.Create(CultureInfo.InvariantCulture, $"{2 * (length + footprint.Height) * 1000:0} mm"),
            Shape = SampleShape.CreateCurveLoop(footprint),
            Values = memberName => memberName switch
            {
                "GetExactLength" => ToFeet(2 * (length + footprint.Height)),
                "IsOpen" => false,
                "HasPlane" => true,
                "NumberOfCurves" => 4,
                _ => null
            }
        };
    }

    private static SampleObject CreateMesh(Footprint footprint)
    {
        var shape = SampleShape.CreateMesh(footprint);
        var triangleCount = shape.Triangles.Count / 3;

        return new SampleObject("Autodesk.Revit.DB.Mesh", "Mesh")
        {
            Description = $"{triangleCount} triangles",
            Shape = shape,
            Values = memberName => memberName switch
            {
                "NumTriangles" => triangleCount,
                "Vertices" => Collection([.. shape.Points.Select(CreatePoint).Select(static point => CreatePointObject(point.Text, point))]),
                "IsClosed" => false,
                _ => null
            }
        };
    }

    private static SampleObject CreateSolid(Footprint footprint)
    {
        return new SampleObject("Autodesk.Revit.DB.Solid", "Solid")
        {
            Description = string.Create(CultureInfo.InvariantCulture, $"{footprint.Width * footprint.Depth * footprint.Height:0.###} m³"),
            Shape = SampleShape.CreateSolid(footprint),
            Values = memberName => memberName switch
            {
                "Volume" => GetCubicFeet(footprint),
                "SurfaceArea" => ToSquareFeet(2 * (footprint.Width * footprint.Depth + footprint.Width * footprint.Height + footprint.Depth * footprint.Height)),
                "Faces" => Collection([CreateFace("Exterior", footprint), CreateFace("Interior", footprint)]),
                "Edges" => Collection([CreateEdge(footprint)]),
                "GetBoundingBox" => CreateBox("BoundingBoxXYZ", footprint),
                "ComputeCentroid" => CreatePoint(footprint.X + footprint.Width / 2, footprint.Y + footprint.Depth / 2, footprint.Bottom + footprint.Height / 2),
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates a point or a direction with its coordinates.
    /// </summary>
    /// <param name="name">The name of the object.</param>
    /// <param name="point">The coordinates.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreatePointObject(string name, VectorValue point)
    {
        return new SampleObject("Autodesk.Revit.DB.XYZ", name)
        {
            Description = name == point.Text ? null : point.Text,
            Shape = CreatePointShape(point),
            Values = memberName => memberName switch
            {
                "X" => point.X,
                "Y" => point.Y,
                "Z" => point.Z,
                _ => null
            }
        };
    }

    // A vector of the length 1 is a direction, and Revit draws only points
    private static SampleShape? CreatePointShape(VectorValue point)
    {
        var length = Math.Sqrt(point.X * point.X + point.Y * point.Y + point.Z * point.Z);

        return Math.Abs(length - 1) < DirectionTolerance ? null : new SampleShape(ShapeKind.Point, [new ShapePoint { XMillimeters = point.X * MillimetersInFoot, YMillimeters = point.Y * MillimetersInFoot, ZMillimeters = point.Z * MillimetersInFoot }]);
    }

    private static VectorValue CreatePoint(ShapePoint point)
    {
        return Vector(Math.Round(point.XMillimeters / MillimetersInFoot, 10), Math.Round(point.YMillimeters / MillimetersInFoot, 10), Math.Round(point.ZMillimeters / MillimetersInFoot, 10));
    }

    private static double GetCubicFeet(Footprint footprint)
    {
        return Math.Round(footprint.Width * footprint.Depth * footprint.Height / (MetersInFoot * MetersInFoot * MetersInFoot), 10);
    }

    private static VectorValue CreateDirection(Footprint footprint)
    {
        return footprint.IsHorizontal ? Vector(1, 0, 0) : Vector(0, 1, 0);
    }

    private static VectorValue CreatePoint(double x, double y, double z)
    {
        return Vector(ToFeet(x), ToFeet(y), ToFeet(z));
    }
}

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
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Geometry;

/// <summary>
///     Creates the objects of the geometry of an element.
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
        return Round(meters / MetersInFoot);
    }

    /// <summary>
    ///     Converts an area to the internal unit of Revit.
    /// </summary>
    /// <param name="squareMeters">The area in square meters.</param>
    /// <returns>The area in square feet.</returns>
    public static double ToSquareFeet(double squareMeters)
    {
        return Round(squareMeters / (MetersInFoot * MetersInFoot));
    }

    /// <summary>
    ///     Converts a volume to the internal unit of Revit.
    /// </summary>
    /// <param name="cubicMeters">The volume in cubic meters.</param>
    /// <returns>The volume in cubic feet.</returns>
    public static double ToCubicFeet(double cubicMeters)
    {
        return Round(cubicMeters / (MetersInFoot * MetersInFoot * MetersInFoot));
    }

    /// <summary>
    ///     Converts a point to the internal unit of Revit.
    /// </summary>
    /// <param name="point">The point in meters.</param>
    /// <returns>The point in feet.</returns>
    public static VectorValue CreatePoint(SpacePoint point)
    {
        return Vector(ToFeet(point.X), ToFeet(point.Y), ToFeet(point.Z));
    }

    /// <summary>
    ///     Creates the place of an element.
    /// </summary>
    /// <param name="geometry">The geometry of the element.</param>
    /// <returns>The location along a curve, the location at a point, or a location without a value.</returns>
    public static SampleObject CreateLocation(ElementGeometry geometry)
    {
        return geometry switch
        {
            { Axis: { } axis } => new SampleObject("Autodesk.Revit.DB.LocationCurve", "LocationCurve")
            {
                Values = memberName => memberName switch
                {
                    "Curve" => CreateCurve(axis),
                    "JoinType" => Enumeration("Miter"),
                    _ => null
                }
            },
            { Position: { } position } => new SampleObject("Autodesk.Revit.DB.LocationPoint", "LocationPoint")
            {
                Values = memberName => memberName switch
                {
                    "Point" => CreatePoint(position),
                    "Rotation" => Round(geometry.QuarterTurns * Math.PI / 2),
                    _ => null
                }
            },
            _ => new SampleObject("Autodesk.Revit.DB.Location", "Location")
        };
    }

    /// <summary>
    ///     Creates a line or an arc.
    /// </summary>
    /// <param name="curve">The curve.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateCurve(SpaceCurve curve)
    {
        return new SampleObject(curve.Circle is null ? "Autodesk.Revit.DB.Line" : "Autodesk.Revit.DB.Arc", curve.Circle is null ? "Line" : "Arc")
        {
            Description = FormatLength(curve.Length),
            Shape = SampleShape.Create(curve),
            Values = memberName => memberName switch
            {
                "Length" or "ApproximateLength" => ToFeet(curve.Length),
                "GetEndPoint" => new SampleCollection(2, () => [CreatePointObject("Start", CreatePoint(curve.Start)), CreatePointObject("End", CreatePoint(curve.End))]) { Unit = "variants" },
                "Tessellate" => Collection([.. curve.Points.Select(CreatePoint).Select(static point => CreatePointObject(point.Text, point))]),
                "IsBound" => true,
                "IsClosed" => false,
                "IsCyclic" => curve.Circle is not null,
                _ => curve.Circle is { } circle ? GetArcValue(memberName, curve, circle) : GetLineValue(memberName, curve)
            }
        };
    }

    /// <summary>
    ///     Creates a face of a solid.
    /// </summary>
    /// <param name="face">The face.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateFace(SolidFace face)
    {
        return new SampleObject(face.Circle is null ? "Autodesk.Revit.DB.PlanarFace" : "Autodesk.Revit.DB.CylindricalFace", face.Name)
        {
            Description = string.Create(CultureInfo.InvariantCulture, $"{face.Area:0.##} m²"),
            Shape = SampleShape.Create(face),
            Values = memberName => memberName switch
            {
                "Area" => ToSquareFeet(face.Area),
                "Origin" => CreatePoint(face.Circle?.Center ?? face.Loops[0][0].Start),
                "Reference" => new SampleObject("Autodesk.Revit.DB.Reference", "Reference"),
                "GetEdgesAsCurveLoops" => Collection([.. face.Loops.Select(CreateCurveLoop)]),
                "Triangulate" => CreateMesh(face),
                "IsTwoSided" => true,
                "IsCyclic" => face.Circle is not null,
                "FaceNormal" => CreateDirection(face.Normal),
                "XVector" => CreateDirection(face.XVector),
                "YVector" or "Axis" => CreateDirection(face.YVector),
                "Radius" when face.Circle is { } circle => new SampleCollection(2, () => [CreatePointObject("0", CreatePoint(face.Normal * circle.Radius)), CreatePointObject("1", CreatePoint(face.XVector * circle.Radius))]) { Unit = "variants" },
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates an edge of a solid.
    /// </summary>
    /// <param name="edge">The curve of the edge.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateEdge(SpaceCurve edge)
    {
        return new SampleObject("Autodesk.Revit.DB.Edge", "Edge")
        {
            Description = FormatLength(edge.Length),
            Shape = SampleShape.Create(edge),
            Values = memberName => memberName switch
            {
                "ApproximateLength" => ToFeet(edge.Length),
                "AsCurve" => CreateCurve(edge),
                "Tessellate" => Collection([.. edge.Points.Select(CreatePoint).Select(static point => CreatePointObject(point.Text, point))]),
                "Reference" => new SampleObject("Autodesk.Revit.DB.Reference", "Reference"),
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates the box around an element.
    /// </summary>
    /// <param name="name">The view of the box.</param>
    /// <param name="box">The box.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateBox(string name, ElementBox box)
    {
        return new SampleObject("Autodesk.Revit.DB.BoundingBoxXYZ", name)
        {
            Description = string.Create(CultureInfo.InvariantCulture, $"{box.Size.X * 1000:0} x {box.Size.Y * 1000:0} x {box.Size.Z * 1000:0} mm"),
            Shape = SampleShape.Create(box),
            Values = memberName => memberName switch
            {
                "Min" => CreatePoint(box.Minimum),
                "Max" => CreatePoint(box.Maximum),
                "Centroid" => CreatePoint(box.Center),
                "Volume" => ToCubicFeet(box.Size.X * box.Size.Y * box.Size.Z),
                "Enabled" => true,
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates the geometry of an element for each detail level.
    /// </summary>
    /// <param name="solid">The solid of the element.</param>
    /// <returns>The variants of the geometry.</returns>
    public static SampleCollection CreateGeometry(SampleSolid solid)
    {
        string[] views = ["Active view", .. DetailLevels.Select(static detailLevel => $"Model, {detailLevel} detail level")];
        string[] names = [.. views, .. views.Select(static view => $"{view}, including non-visible objects")];

        return new SampleCollection(names.Length, () => names.Select(name => new SampleObject("Autodesk.Revit.DB.GeometryElement", name)
        {
            Description = "1 solid",
            Values = memberName => memberName switch
            {
                "GetEnumerator" => Collection([CreateSolid(solid)]),
                "GetBoundingBox" => CreateBox("BoundingBoxXYZ", solid.Box),
                _ => null
            }
        })) { Unit = "variants" };
    }

    private static SampleObject CreateCurveLoop(IReadOnlyList<SpaceCurve> loop)
    {
        var length = loop.Sum(static curve => curve.Length);

        return new SampleObject("Autodesk.Revit.DB.CurveLoop", "CurveLoop")
        {
            Description = FormatLength(length),
            Shape = SampleShape.CreateCurveLoop(loop),
            Values = memberName => memberName switch
            {
                "GetExactLength" => ToFeet(length),
                "IsOpen" => false,
                "HasPlane" => true,
                "NumberOfCurves" => loop.Count,
                _ => null
            }
        };
    }

    private static SampleObject CreateMesh(SolidFace face)
    {
        var shape = SampleShape.CreateMesh(face);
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

    private static SampleObject CreateSolid(SampleSolid solid)
    {
        return new SampleObject("Autodesk.Revit.DB.Solid", "Solid")
        {
            Description = string.Create(CultureInfo.InvariantCulture, $"{solid.Volume:0.###} m³"),
            Shape = SampleShape.Create(solid),
            Values = memberName => memberName switch
            {
                "Volume" => ToCubicFeet(solid.Volume),
                "SurfaceArea" => ToSquareFeet(solid.SurfaceArea),
                "Faces" => Collection([.. solid.Faces.Select(CreateFace)]),
                "Edges" => Collection([.. solid.Edges.Select(CreateEdge)]),
                "GetBoundingBox" => CreateBox("BoundingBoxXYZ", solid.Box),
                "ComputeCentroid" => CreatePoint(solid.Centroid),
                _ => null
            }
        };
    }

    private static SampleValue? GetLineValue(string memberName, SpaceCurve line)
    {
        return memberName switch
        {
            "Direction" => CreateDirection((line.End - line.Start).Normalize()),
            "Origin" => CreatePoint(line.Start),
            _ => default(SampleValue?)
        };
    }

    private static SampleValue? GetArcValue(string memberName, SpaceCurve curve, SpaceCircle circle)
    {
        var xDirection = (curve.Start - circle.Center).Normalize();

        return memberName switch
        {
            "Center" => CreatePoint(circle.Center),
            "Radius" => ToFeet(circle.Radius),
            "Normal" => CreateDirection(circle.Normal),
            "XDirection" => CreateDirection(xDirection),
            "YDirection" => CreateDirection(circle.Normal.Cross(xDirection)),
            "Period" => Round(Math.Tau),
            _ => null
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
        return Vector(Round(point.XMillimeters / MillimetersInFoot), Round(point.YMillimeters / MillimetersInFoot), Round(point.ZMillimeters / MillimetersInFoot));
    }

    private static VectorValue CreateDirection(SpacePoint direction)
    {
        return Vector(Round(direction.X), Round(direction.Y), Round(direction.Z));
    }

    // The sum with zero converts -0 to 0, because the text of a point contains the sign
    private static double Round(double value)
    {
        return Math.Round(value, 10) + 0.0;
    }

    private static string FormatLength(double meters)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{meters * 1000:0} mm");
    }
}

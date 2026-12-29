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
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Geometry;

/// <summary>
///     Creates the objects of the geometry of an element.
/// </summary>
internal static class SampleGeometry
{
    /// <summary>
    ///     The difference of the length of a direction from 1.
    /// </summary>
    /// <remarks>The method <c>XYZ.IsZeroLength</c> of the Revit API has this tolerance.</remarks>
    private const double DirectionTolerance = 1e-9;

    /// <summary>
    ///     The number of the digits after the point of a coordinate.
    /// </summary>
    private const int CoordinateDigits = 10;

    private static readonly string[] DetailLevels = ["coarse", "fine", "medium", "undefined"];

    /// <summary>
    ///     Converts a length to the internal unit of Revit.
    /// </summary>
    /// <param name="meters">The length in meters.</param>
    /// <returns>The length in feet.</returns>
    public static double ToFeet(double meters)
    {
        return CreateLength(meters).InternalValue;
    }

    /// <summary>
    ///     Converts an area to the internal unit of Revit.
    /// </summary>
    /// <param name="squareMeters">The area in square meters.</param>
    /// <returns>The area in square feet.</returns>
    public static double ToSquareFeet(double squareMeters)
    {
        return SampleQuantity.FromSquareMeters(squareMeters).InternalValue;
    }

    /// <summary>
    ///     Converts a volume to the internal unit of Revit.
    /// </summary>
    /// <param name="cubicMeters">The volume in cubic meters.</param>
    /// <returns>The volume in cubic feet.</returns>
    public static double ToCubicFeet(double cubicMeters)
    {
        return SampleQuantity.FromCubicMeters(cubicMeters).InternalValue;
    }

    /// <summary>
    ///     Converts a point to the internal unit of Revit.
    /// </summary>
    /// <param name="point">The point in meters.</param>
    /// <returns>The point in feet.</returns>
    public static VectorValue CreatePoint(SpacePoint point)
    {
        return Vector(ToFeet(Round(point.X)), ToFeet(Round(point.Y)), ToFeet(Round(point.Z)));
    }

    /// <summary>
    ///     Creates the place of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="geometry">The geometry of the element.</param>
    /// <param name="joinType">The connection with the next element at the ends of a curve.</param>
    /// <returns>The location along a curve, the location at a point, or a location without a value.</returns>
    public static SampleObject CreateLocation(SampleElement element, ElementGeometry geometry, string joinType = "None")
    {
        return geometry switch
        {
            { Axis: { } axis } => new SampleObject("Autodesk.Revit.DB.LocationCurve", "LocationCurve")
            {
                Values = memberName => memberName switch
                {
                    "Curve" => CreateCurve(axis),
                    "JoinType" => Enumeration(joinType),
                    _ => GetLocationValue(element, memberName)
                }
            },
            { Position: { } position } => new SampleObject("Autodesk.Revit.DB.LocationPoint", "LocationPoint")
            {
                Values = memberName => memberName switch
                {
                    "Point" => CreatePoint(position),
                    "Rotation" => Round(geometry.Angle),
                    _ => GetLocationValue(element, memberName)
                }
            },
            _ => new SampleObject("Autodesk.Revit.DB.Location", "Location") { Values = memberName => GetLocationValue(element, memberName) }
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
            Quantity = CreateLength(curve.Length),
            Shape = SampleShape.Create(curve),
            Values = memberName => memberName switch
            {
                "Length" or "ApproximateLength" => ToFeet(curve.Length),
                "GetEndPoint" => new SampleCollection(2, () => [CreatePointObject("Start", CreatePoint(curve.Start)), CreatePointObject("End", CreatePoint(curve.End))]) { Unit = "variants" },
                "Tessellate" => Collection([.. curve.Points.Select(CreatePoint).Select(static point => CreatePointObject(point.Text, point))]),
                "IsBound" => true,
                "IsClosed" => false,
                "IsCyclic" => curve.Circle is not null,
                "Clone" => CreateCurve(curve),
                _ => (curve.Circle is { } circle ? GetArcValue(memberName, curve, circle) : GetLineValue(memberName, curve)) ?? GeometryValues.Find(element: null, "Curve", memberName)
            }
        };
    }

    /// <summary>
    ///     Creates a face of a solid.
    /// </summary>
    /// <param name="element">The element with the solid.</param>
    /// <param name="face">The face.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateFace(SampleElement element, SolidFace face)
    {
        return new SampleObject(face.Circle is null ? "Autodesk.Revit.DB.PlanarFace" : "Autodesk.Revit.DB.CylindricalFace", face.Circle is null ? "PlanarFace" : "CylindricalFace")
        {
            Quantity = SampleQuantity.FromSquareMeters(face.Area),
            Shape = SampleShape.Create(face),
            Values = memberName => memberName switch
            {
                "Area" => ToSquareFeet(face.Area),
                "Origin" => CreatePoint(face.Circle?.Center ?? face.Loops[0][0].Start),
                "GetEdgesAsCurveLoops" => Collection([.. face.Loops.Select(CreateCurveLoop)]),
                "Triangulate" => CreateMesh(face),
                "IsTwoSided" => true,
                "IsCyclic" => face.Circle is not null,
                "FaceNormal" => CreateDirection(face.Normal),
                "XVector" => CreateDirection(face.XVector),
                "YVector" or "Axis" => CreateDirection(face.YVector),
                "Radius" when face.Circle is { } circle => new SampleCollection(2, () => [CreatePointObject("0", CreatePoint(face.Normal * circle.Radius)), CreatePointObject("1", CreatePoint(face.XVector * circle.Radius))]) { Unit = "variants" },
                _ => GeometryValues.Find(element, face.Name, memberName)
            }
        };
    }

    /// <summary>
    ///     Creates an edge of a solid.
    /// </summary>
    /// <param name="element">The element with the solid.</param>
    /// <param name="edge">The curve of the edge.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateEdge(SampleElement element, SpaceCurve edge)
    {
        return new SampleObject("Autodesk.Revit.DB.Edge", "Edge")
        {
            Quantity = CreateLength(edge.Length),
            Shape = SampleShape.Create(edge),
            Values = memberName => memberName switch
            {
                "ApproximateLength" => ToFeet(edge.Length),
                "AsCurve" => CreateCurve(edge),
                "Tessellate" => Collection([.. edge.Points.Select(CreatePoint).Select(static point => CreatePointObject(point.Text, point))]),
                _ => GeometryValues.Find(element, "Edge", memberName)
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
            Shape = SampleShape.Create(box),
            Values = memberName => memberName switch
            {
                "Min" => CreatePoint(box.Minimum),
                "Max" => CreatePoint(box.Maximum),
                "Centroid" => CreatePoint(box.Center),
                "Volume" => ToCubicFeet(box.Size.X * box.Size.Y * box.Size.Z),
                "Enabled" or "IsSet" => true,
                "isEmpty" => false,
                "Transform" => CreateTransform(new SpacePoint(0, 0, 0), new SpacePoint(1, 0, 0), new SpacePoint(0, 1, 0)),
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates the geometry of an element for each detail level.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="solid">The solid of the element.</param>
    /// <returns>The variants of the geometry.</returns>
    public static SampleCollection CreateGeometry(SampleElement element, SampleSolid solid)
    {
        string[] views = ["Active view", .. DetailLevels.Select(static detailLevel => $"Model, {detailLevel} detail level")];
        string[] names = [.. views, .. views.Select(static view => $"{view}, including non-visible objects")];

        return new SampleCollection(names.Length, () => names.Select(name => CreateGeometryElement(element, solid, name))) { Unit = "variants" };
    }

    /// <summary>
    ///     Creates the object that contains the solid of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="solid">The solid.</param>
    /// <param name="name">The name of the object.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateGeometryElement(SampleElement element, SampleSolid solid, string name)
    {
        return new SampleObject("Autodesk.Revit.DB.GeometryElement", name)
        {
            Description = "1 solid",
            Values = memberName => memberName switch
            {
                "GetEnumerator" or "m_pObjects" => Collection([CreateSolid(element, solid)]),
                "GetBoundingBox" => CreateBox("BoundingBoxXYZ", solid.Box),
                _ => GeometryValues.Find(element, name, memberName)
            }
        };
    }

    /// <summary>
    ///     Creates the place of an instance in the model.
    /// </summary>
    /// <param name="origin">The origin of the family.</param>
    /// <param name="xDirection">The direction of the X axis of the family.</param>
    /// <param name="yDirection">The direction of the Y axis of the family.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateTransform(SpacePoint origin, SpacePoint xDirection, SpacePoint yDirection)
    {
        // A mirrored instance has a left-handed coordinate system
        var determinant = Math.Round(xDirection.X * yDirection.Y - xDirection.Y * yDirection.X, CoordinateDigits);
        var hasRotation = Math.Abs(xDirection.X - 1) > DirectionTolerance || determinant < 0;
        var hasShift = origin != new SpacePoint(0, 0, 0);

        return new SampleObject("Autodesk.Revit.DB.Transform", "Transform")
        {
            Values = memberName => memberName switch
            {
                "Origin" => CreatePoint(origin),
                "BasisX" => CreateDirection(xDirection),
                "BasisY" => CreateDirection(yDirection),
                "BasisZ" => CreateDirection(new SpacePoint(0, 0, 1)),
                "Determinant" => determinant,
                "Scale" => 1,
                "HasReflection" => determinant < 0,
                "IsConformal" => true,
                "IsIdentity" => !hasRotation && !hasShift,
                "IsTranslation" => !hasRotation,
                "Inverse" => CreateInverse(origin, xDirection, yDirection),
                _ => null
            }
        };
    }

    /// <summary>
    ///     Creates a reference to an element or to a part of its geometry.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="referenceType">The name of the type in the Revit API.</param>
    /// <returns>The object.</returns>
    public static SampleObject CreateReference(SampleElement element, string referenceType)
    {
        return GeometryValues.CreateReference(element, referenceType);
    }

    /// <summary>
    ///     The rows of a rotation are the columns of its inverse.
    /// </summary>
    private static SampleObject CreateInverse(SpacePoint origin, SpacePoint xDirection, SpacePoint yDirection)
    {
        var inverseX = new SpacePoint(xDirection.X, yDirection.X, 0);
        var inverseY = new SpacePoint(xDirection.Y, yDirection.Y, 0);

        return CreateTransform((inverseX * origin.X + inverseY * origin.Y + new SpacePoint(0, 0, origin.Z)) * -1, inverseX, inverseY);
    }

    private static SampleValue? GetLocationValue(SampleElement element, string memberName)
    {
        return memberName switch
        {
            "getAPIElement" => element,
            "IsReadOnly" => false,
            _ => null
        };
    }

    private static SampleObject CreateCurveLoop(IReadOnlyList<SpaceCurve> loop)
    {
        var length = loop.Sum(static curve => curve.Length);

        return new SampleObject("Autodesk.Revit.DB.CurveLoop", "CurveLoop")
        {
            Quantity = CreateLength(length),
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

    private static SampleObject CreateSolid(SampleElement element, SampleSolid solid)
    {
        return new SampleObject("Autodesk.Revit.DB.Solid", "Solid")
        {
            Quantity = SampleQuantity.FromCubicMeters(solid.Volume),
            Shape = SampleShape.Create(solid),
            Values = memberName => memberName switch
            {
                "Volume" => ToCubicFeet(solid.Volume),
                "SurfaceArea" => ToSquareFeet(solid.SurfaceArea),
                "Faces" => Collection([.. solid.Faces.Select(face => CreateFace(element, face))]),
                "Edges" => Collection([.. solid.Edges.Select(edge => CreateEdge(element, edge))]),
                "GetBoundingBox" => CreateBox("BoundingBoxXYZ", solid.Box),
                "ComputeCentroid" => CreatePoint(solid.Centroid),
                _ => GeometryValues.Find(element, "Solid", memberName)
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
                _ => GetVectorValue(point, memberName)
            }
        };
    }

    /// <summary>
    ///     Checks whether the length of a vector is 1.
    /// </summary>
    /// <param name="vector">The coordinates in feet.</param>
    /// <returns><see langword="true" /> if the vector is a direction; <see langword="false" /> if it is a point.</returns>
    public static bool IsDirection(VectorValue vector)
    {
        return Math.Abs(GetLength(vector) - 1) < DirectionTolerance;
    }

    private static SampleValue? GetVectorValue(VectorValue point, string memberName)
    {
        var length = GetLength(point);

        return memberName switch
        {
            "GetLength" => Round(length),
            "IsUnitLength" => IsDirection(point),
            "IsZeroLength" => length < DirectionTolerance,
            "Negate" => Vector(0 - point.X, 0 - point.Y, 0 - point.Z),
            // Revit returns the vector itself if its length is zero
            "Normalize" => length < DirectionTolerance ? point : Vector(Round(point.X / length), Round(point.Y / length), Round(point.Z / length)),
            "ToString" => string.Create(CultureInfo.InvariantCulture, $"({point.X:F9}, {point.Y:F9}, {point.Z:F9})"),
            _ => null
        };
    }

    private static double GetLength(VectorValue vector)
    {
        return Math.Sqrt(vector.X * vector.X + vector.Y * vector.Y + vector.Z * vector.Z);
    }

    // A vector of the length 1 is a direction, and Revit draws only points
    private static SampleShape? CreatePointShape(VectorValue point)
    {
        return IsDirection(point) ? null : new SampleShape(ShapeKind.Point, [new ShapePoint { XMillimeters = DisplayUnit.Millimeters.FromInternal(point.X), YMillimeters = DisplayUnit.Millimeters.FromInternal(point.Y), ZMillimeters = DisplayUnit.Millimeters.FromInternal(point.Z) }]);
    }

    private static VectorValue CreatePoint(ShapePoint point)
    {
        return CreatePoint(new SpacePoint(point.XMillimeters / 1000, point.YMillimeters / 1000, point.ZMillimeters / 1000));
    }

    /// <summary>
    ///     Creates a direction without the error of the rounding.
    /// </summary>
    /// <param name="direction">The direction.</param>
    /// <returns>The coordinates of the direction.</returns>
    public static VectorValue CreateDirection(SpacePoint direction)
    {
        return Vector(Round(direction.X), Round(direction.Y), Round(direction.Z));
    }

    // The sum with zero converts -0 to 0, because the text of a point contains the sign
    private static double Round(double value)
    {
        return Math.Round(value, CoordinateDigits) + 0.0;
    }

    private static SampleQuantity CreateLength(double meters)
    {
        return SampleQuantity.FromMillimeters(meters * 1000);
    }
}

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
using RevitLookup.Playground.Revit.Model.Geometry;

namespace Autodesk.Revit.DB;

/// <summary>A point or a vector in the internal unit of Revit, the foot.</summary>
public class XYZ
{
    internal readonly (double X, double Y, double Z) m_proxy;

    public XYZ(double x, double y, double z)
    {
        m_proxy = (x, y, z);
    }

    public static XYZ Zero => new(0, 0, 0);
    public static XYZ BasisX => new(1, 0, 0);
    public static XYZ BasisY => new(0, 1, 0);
    public static XYZ BasisZ => new(0, 0, 1);
    public double X => m_proxy.X;
    public double Y => m_proxy.Y;
    public double Z => m_proxy.Z;
    public static XYZ operator +(XYZ left, XYZ right) => new(left.X + right.X, left.Y + right.Y, left.Z + right.Z);
    public static XYZ operator -(XYZ left, XYZ right) => new(left.X - right.X, left.Y - right.Y, left.Z - right.Z);
    public static XYZ operator *(XYZ left, double value) => new(left.X * value, left.Y * value, left.Z * value);
    public static XYZ operator /(XYZ left, double value) => new(left.X / value, left.Y / value, left.Z / value);
    public double GetLength() => SampleGeometry.Round(Math.Sqrt(DotProduct(this)));
    public bool IsUnitLength() => Math.Abs(DotProduct(this) - 1) < SampleGeometry.Tolerance;
    public bool IsZeroLength() => DotProduct(this) < SampleGeometry.Tolerance * SampleGeometry.Tolerance;
    public XYZ Negate() => new(0 - X, 0 - Y, 0 - Z);
    public XYZ Normalize() => IsZeroLength() ? this : SampleGeometry.CreateDirection(new SpacePoint(X, Y, Z).Normalize());
    public double DotProduct(XYZ source) => X * source.X + Y * source.Y + Z * source.Z;
    public XYZ CrossProduct(XYZ source) => new(Y * source.Z - Z * source.Y, Z * source.X - X * source.Z, X * source.Y - Y * source.X);
    public double DistanceTo(XYZ source) => (this - source).GetLength();
    public bool IsAlmostEqualTo(XYZ source) => DistanceTo(source) < SampleGeometry.Tolerance;
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"({X:F9}, {Y:F9}, {Z:F9})");
}

/// <summary>A point on a surface.</summary>
public class UV
{
    internal readonly (double U, double V) m_proxy;

    public UV(double u, double v)
    {
        m_proxy = (u, v);
    }

    public double U => m_proxy.U;
    public double V => m_proxy.V;
    public static UV operator +(UV left, UV right) => new(left.U + right.U, left.V + right.V);
    public static UV operator /(UV left, double value) => new(left.U / value, left.V / value);
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"({U:F9}, {V:F9})");
}

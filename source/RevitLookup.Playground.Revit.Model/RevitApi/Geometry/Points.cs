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

    public double X => m_proxy.X;
    public double Y => m_proxy.Y;
    public double Z => m_proxy.Z;

    public static XYZ operator +(XYZ left, XYZ right)
    {
        return new XYZ(left.X + right.X, left.Y + right.Y, left.Z + right.Z);
    }

    public bool IsUnitLength()
    {
        return Math.Abs(DotProduct(this) - 1) < GeometryConverter.Tolerance;
    }

    public bool IsZeroLength()
    {
        return DotProduct(this) < GeometryConverter.Tolerance * GeometryConverter.Tolerance;
    }

    public XYZ Normalize()
    {
        return IsZeroLength() ? this : GeometryConverter.CreateDirection(new SpacePoint(X, Y, Z).Normalize());
    }

    public double DotProduct(XYZ source)
    {
        return X * source.X + Y * source.Y + Z * source.Z;
    }

    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"({X:F9}, {Y:F9}, {Z:F9})");
    }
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

    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"({U:F9}, {V:F9})");
    }
}

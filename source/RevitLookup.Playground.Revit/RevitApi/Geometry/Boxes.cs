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

using System.Runtime.CompilerServices;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace Autodesk.Revit.DB;

/// <summary>A coordinate system.</summary>
public class Transform
{
    internal readonly (XYZ Origin, XYZ BasisX, XYZ BasisY) m_proxy;

    internal Transform(XYZ origin, XYZ basisX, XYZ basisY)
    {
        m_proxy = (origin, basisX, basisY);
    }

    public static Transform Identity => new(XYZ.Zero, XYZ.BasisX, XYZ.BasisY);
    public XYZ Origin => m_proxy.Origin;
    public XYZ BasisX => m_proxy.BasisX;
    public XYZ BasisY => m_proxy.BasisY;
    public XYZ BasisZ => XYZ.BasisZ;
    public double Determinant => SampleGeometry.Round(BasisX.CrossProduct(BasisY).Z);
    public bool HasReflection => Determinant < 0;
    public bool IsIdentity => IsTranslation && Origin.IsZeroLength();
    public bool IsTranslation => BasisX.IsAlmostEqualTo(XYZ.BasisX) && BasisY.IsAlmostEqualTo(XYZ.BasisY);

    public Transform Inverse
    {
        get
        {
            var (inverseX, inverseY) = (new XYZ(BasisX.X, BasisY.X, 0), new XYZ(BasisX.Y, BasisY.Y, 0));
            return new Transform((inverseX * Origin.X + inverseY * Origin.Y + XYZ.BasisZ * Origin.Z).Negate(), inverseX, inverseY);
        }
    }

    public XYZ OfPoint(XYZ point) => Origin + OfVector(point);
    public XYZ OfVector(XYZ vec) => BasisX * vec.X + BasisY * vec.Y + BasisZ * vec.Z;
}

/// <summary>A box in the space of the model.</summary>
public class BoundingBoxXYZ : APIObject
{
    internal readonly (XYZ Min, XYZ Max) m_proxy;

    internal BoundingBoxXYZ(ElementBox box)
    {
        m_proxy = (SampleGeometry.CreatePoint(box.Minimum), SampleGeometry.CreatePoint(box.Maximum));
    }

    public XYZ Min => m_proxy.Min;
    public XYZ Max => m_proxy.Max;
    public Transform Transform => Transform.Identity;
    public bool Enabled => true;
    [SpecialName] public XYZ get_Bounds(int bound) => bound == 0 ? Min : Max;
    [SpecialName] public bool get_BoundEnabled(int bound, int dim) => true;
    [SpecialName] public bool get_MinEnabled(int dim) => true;
    [SpecialName] public bool get_MaxEnabled(int dim) => true;
}

/// <summary>A rectangle in the parameters of a surface or in the plane of a sheet.</summary>
public class BoundingBoxUV
{
    internal readonly (UV Min, UV Max) m_proxy;

    internal BoundingBoxUV(double maximumU, double maximumV)
    {
        m_proxy = (new UV(0, 0), new UV(maximumU, maximumV));
    }

    public UV Min => m_proxy.Min;
    public UV Max => m_proxy.Max;
}

/// <summary>A box without a coordinate system.</summary>
public class Outline : IDisposable
{
    internal readonly (XYZ Minimum, XYZ Maximum) m_proxy;

    public Outline(XYZ minimumPoint, XYZ maximumPoint)
    {
        m_proxy = (minimumPoint, maximumPoint);
    }

    public XYZ MinimumPoint => m_proxy.Minimum;
    public XYZ MaximumPoint => m_proxy.Maximum;
    public void Dispose() { }
}

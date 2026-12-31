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

using System.Collections;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace Autodesk.Revit.DB;

/// <summary>A line or an arc.</summary>
public abstract class Curve : GeometryObject
{
    internal new readonly (SampleElement? Element, SpaceCurve Curve) m_proxy;

    private protected Curve(SampleElement? element, SpaceCurve curve) : base(element)
    {
        m_proxy = (element, curve);
    }

    public double Length => SampleGeometry.ToFeet(m_proxy.Curve.Length);
    public bool IsBound => true;
    public bool IsCyclic => m_proxy.Curve.Circle is not null;
    public Reference? Reference => m_proxy.Element is null ? null : new Reference(m_proxy.Element, this);
    public XYZ GetEndPoint(int index) => SampleGeometry.CreatePoint(index == 0 ? m_proxy.Curve.Start : m_proxy.Curve.End);
    public IList<XYZ> Tessellate() => [.. m_proxy.Curve.Points.Select(SampleGeometry.CreatePoint)];

    internal static Curve Create(SpaceCurve curve, SampleElement? element)
    {
        return curve.Circle is null ? new Line(element, curve) : new Arc(element, curve);
    }
}

/// <summary>A straight line.</summary>
public class Line : Curve
{
    internal Line(SampleElement? element, SpaceCurve curve) : base(element, curve)
    {
    }
}

/// <summary>A part of a circle.</summary>
public class Arc : Curve
{
    internal Arc(SampleElement? element, SpaceCurve curve) : base(element, curve)
    {
    }

    public XYZ Center => SampleGeometry.CreatePoint(m_proxy.Curve.Circle!.Center);
}

/// <summary>The curves of a boundary.</summary>
public class CurveLoop : IEnumerable<Curve>, IDisposable
{
    internal readonly IReadOnlyList<SpaceCurve> m_proxy;

    internal CurveLoop(IReadOnlyList<SpaceCurve> curves)
    {
        m_proxy = curves;
    }

    public double GetExactLength() => SampleGeometry.ToFeet(m_proxy.Sum(static curve => curve.Length));
    public bool IsOpen() => false;
    public IEnumerator<Curve> GetEnumerator() => m_proxy.Select(static curve => Curve.Create(curve, element: null)).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public void Dispose() { }
}

/// <summary>The place of an element in the model.</summary>
public class Location : APIObject
{
    internal readonly SampleElement m_proxy;

    private protected Location(SampleElement element)
    {
        m_proxy = element;
    }

    internal static Location? Create(SampleElement element)
    {
        return element.Geometry switch
        {
            null => null,
            { Axis: not null } => new LocationCurve(element),
            { Position: not null } => new LocationPoint(element),
            _ => new Location(element)
        };
    }
}

/// <summary>The curve of an element.</summary>
public class LocationCurve : Location
{
    internal LocationCurve(SampleElement element) : base(element)
    {
    }

    public Curve Curve => Curve.Create(m_proxy.Geometry!.Axis!, element: null);
}

/// <summary>The point of an element.</summary>
public class LocationPoint : Location
{
    internal LocationPoint(SampleElement element) : base(element)
    {
    }

    public XYZ Point => SampleGeometry.CreatePoint(m_proxy.Geometry!.Position!.Value);
}

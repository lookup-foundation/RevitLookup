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
using System.Runtime.CompilerServices;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Elements.Members;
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
    public double ApproximateLength => Length;
    public bool IsBound => true;
    public bool IsCyclic => m_proxy.Curve.Circle is not null;
    public Reference? Reference => m_proxy.Element is null ? null : new Reference(m_proxy.Element, this);
    public XYZ GetEndPoint(int index) => SampleGeometry.CreatePoint(index == 0 ? m_proxy.Curve.Start : m_proxy.Curve.End);
    public Reference? GetEndPointReference(int index) => Reference;
    public double GetEndParameter(int index) => index == 0 ? 0 : Length;
    public XYZ Evaluate(double parameter, bool normalized) => Tessellate()[0] + (GetEndPoint(1) - GetEndPoint(0)) * (normalized ? parameter : parameter / Length);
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

    public XYZ Origin => GetEndPoint(0);
    public XYZ Direction => (GetEndPoint(1) - GetEndPoint(0)).Normalize();
}

/// <summary>A part of a circle.</summary>
public class Arc : Curve
{
    internal Arc(SampleElement? element, SpaceCurve curve) : base(element, curve)
    {
    }

    public XYZ Center => SampleGeometry.CreatePoint(m_proxy.Curve.Circle!.Center);
    public XYZ Normal => SampleGeometry.CreateDirection(m_proxy.Curve.Circle!.Normal);
    public XYZ XDirection => (GetEndPoint(0) - Center).Normalize();
    public XYZ YDirection => Normal.CrossProduct(XDirection);
    public double Radius => SampleGeometry.ToFeet(m_proxy.Curve.Circle!.Radius);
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
    public bool HasPlane() => true;
    public bool IsOpen() => false;
    public int NumberOfCurves() => m_proxy.Count;
    public IEnumerator<Curve> GetEnumerator() => m_proxy.Select(static curve => Curve.Create(curve, element: null)).GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public void Dispose() { }
}

/// <summary>The checks of the boundaries of a face.</summary>
public static class BoundaryValidation
{
    public static bool IsValidHorizontalBoundary(IList<CurveLoop> curveLoops) => curveLoops.All(static loop => loop.All(static curve => Math.Abs(curve.GetEndPoint(0).Z - curve.GetEndPoint(1).Z) < 1e-9));
    public static bool IsValidBoundaryOnSketchPlane(SketchPlane sketchPlane, IList<CurveLoop> curveLoops) => IsValidHorizontalBoundary(curveLoops);
    public static bool IsValidBoundaryOnView(Document document, ElementId viewId, IList<CurveLoop> curveLoops) => IsValidHorizontalBoundary(curveLoops);
}

/// <summary>The functions for the curves that connect points.</summary>
public static class CurveByPointsUtils
{
    public static IList<Reference> GetFaceRegions(Document cda, Reference referenceOfFace) => [];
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
    [SpecialName] public ElementArray get_ElementsAtJoin(int end) => new([.. ElementValues.FindJoinedWalls(m_proxy, end).Select(static element => element.Object)]);
    [SpecialName] public JoinType get_JoinType(int end) => m_proxy.CreateRandom($"JoinType/{end}").WeightedRandom([JoinType.Abut, JoinType.Miter, JoinType.SquareOff], [0.7f, 0.2f, 0.1f]);
}

/// <summary>The point of an element.</summary>
public class LocationPoint : Location
{
    internal LocationPoint(SampleElement element) : base(element)
    {
    }

    public XYZ Point => SampleGeometry.CreatePoint(m_proxy.Geometry!.Position!.Value);
    public double Rotation => SampleGeometry.Round(m_proxy.Geometry!.Angle);
}

/// <summary>A list of elements.</summary>
public class ElementArray(Element[] elements) : APIObject, IEnumerable
{
    internal readonly Element[] m_proxy = elements;
    public int Size => m_proxy.Length;
    public bool IsEmpty => Size == 0;
    public IEnumerator GetEnumerator() => m_proxy.GetEnumerator();
}

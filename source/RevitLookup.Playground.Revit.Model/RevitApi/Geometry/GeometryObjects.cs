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
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace Autodesk.Revit.DB;

/// <summary>A part of the geometry of an element.</summary>
public abstract class GeometryObject
{
    internal readonly SampleElement? m_proxy;

    private protected GeometryObject(SampleElement? element)
    {
        m_proxy = element;
    }
}

/// <summary>The geometry of an element in one view.</summary>
public class GeometryElement : GeometryObject, IEnumerable<GeometryObject>
{
    internal new readonly (SampleElement Element, SampleSolid Solid) m_proxy;

    internal GeometryElement(SampleElement element, SampleSolid solid) : base(element)
    {
        m_proxy = (element, solid);
    }

    public IEnumerator<GeometryObject> GetEnumerator()
    {
        return new GeometryObject[] { new Solid(m_proxy.Element, m_proxy.Solid) }.AsEnumerable().GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}

/// <summary>A closed body.</summary>
public class Solid : GeometryObject
{
    internal new readonly (SampleElement Element, SampleSolid Solid) m_proxy;

    internal Solid(SampleElement element, SampleSolid solid) : base(element)
    {
        m_proxy = (element, solid);
    }

    public double Volume => GeometryConverter.ToCubicFeet(m_proxy.Solid.Volume);
    public FaceArray Faces => new([.. m_proxy.Solid.Faces.Select(face => Face.Create(m_proxy.Element, face))]);
    public EdgeArray Edges => new([.. m_proxy.Solid.Edges.Select(edge => new Edge(m_proxy.Element, edge))]);
}

/// <summary>The faces of a body.</summary>
public class FaceArray(Face[] faces) : IEnumerable
{
    internal readonly Face[] m_proxy = faces;
    public int Size => m_proxy.Length;

    public IEnumerator GetEnumerator()
    {
        return m_proxy.GetEnumerator();
    }
}

/// <summary>The edges of a body.</summary>
public class EdgeArray(Edge[] edges) : IEnumerable
{
    internal readonly Edge[] m_proxy = edges;
    public int Size => m_proxy.Length;

    public IEnumerator GetEnumerator()
    {
        return m_proxy.GetEnumerator();
    }
}

/// <summary>An edge between two faces.</summary>
public class Edge : GeometryObject
{
    internal new readonly (SampleElement Element, SpaceCurve Curve) m_proxy;

    internal Edge(SampleElement element, SpaceCurve curve) : base(element)
    {
        m_proxy = (element, curve);
    }

    public double ApproximateLength => GeometryConverter.ToFeet(m_proxy.Curve.Length);
    public Reference Reference => new(m_proxy.Element, this);

    public Curve AsCurve()
    {
        return Curve.Create(m_proxy.Curve, m_proxy.Element);
    }
}

/// <summary>A face of a body.</summary>
public abstract class Face : GeometryObject
{
    internal new readonly (SampleElement Element, SolidFace Face) m_proxy;

    private protected Face(SampleElement element, SolidFace face) : base(element)
    {
        m_proxy = (element, face);
    }

    public double Area => GeometryConverter.ToSquareFeet(m_proxy.Face.Area);
    public Reference Reference => new(m_proxy.Element, this);

    public IList<CurveLoop> GetEdgesAsCurveLoops()
    {
        return [.. m_proxy.Face.Loops.Select(static loop => new CurveLoop(loop))];
    }

    public Mesh Triangulate()
    {
        return new Mesh(m_proxy.Face);
    }

    internal static Face Create(SampleElement element, SolidFace face)
    {
        return face.Circle is null ? new PlanarFace(element, face) : new CylindricalFace(element, face);
    }
}

/// <summary>A flat face.</summary>
public class PlanarFace : Face
{
    internal PlanarFace(SampleElement element, SolidFace face) : base(element, face)
    {
    }

    public XYZ Origin => GeometryConverter.CreatePoint(m_proxy.Face.Loops[0][0].Start);
    public XYZ FaceNormal => GeometryConverter.CreateDirection(m_proxy.Face.Normal);
    public XYZ XVector => GeometryConverter.CreateDirection(m_proxy.Face.XVector);
}

/// <summary>A face of a cylinder.</summary>
public class CylindricalFace : Face
{
    internal CylindricalFace(SampleElement element, SolidFace face) : base(element, face)
    {
    }
}

/// <summary>The triangles of a face.</summary>
public class Mesh : GeometryObject
{
    internal new readonly SolidFace m_proxy;

    internal Mesh(SolidFace face) : base(element: null)
    {
        m_proxy = face;
    }

    public int NumTriangles => m_proxy.Triangles.Count / 3;
    public IList<XYZ> Vertices => [.. m_proxy.Triangles.Distinct().Select(GeometryConverter.CreatePoint)];
}

/// <summary>A reference to an element or to a part of its geometry.</summary>
public class Reference
{
    internal readonly (SampleElement Element, GeometryObject? Geometry, SampleElement? Link, XYZ? Point) m_proxy;

    internal Reference(SampleElement element, GeometryObject? geometry, SampleElement? link = null, XYZ? point = null)
    {
        m_proxy = (element, geometry, link, point);
    }

    public Reference(Element element) : this(element.m_proxy, geometry: null)
    {
    }

    public ElementId ElementId => (m_proxy.Link ?? m_proxy.Element).ObjectId;
    public ElementId LinkedElementId => m_proxy.Link is null ? ElementId.InvalidElementId : m_proxy.Element.ObjectId;

    public ElementReferenceType ElementReferenceType => m_proxy.Geometry switch
    {
        null => ElementReferenceType.REFERENCE_TYPE_NONE,
        Face => ElementReferenceType.REFERENCE_TYPE_SURFACE,
        _ => ElementReferenceType.REFERENCE_TYPE_LINEAR
    };

    public XYZ? GlobalPoint => m_proxy.Point;

    public string ConvertToStableRepresentation(Document document)
    {
        return m_proxy.Geometry switch
        {
            Face { m_proxy.Face.Name: var name } => $"{m_proxy.Element.UniqueId}:{StableHash.Compute(name) % 10_000}:SURFACE",
            Edge { m_proxy.Curve: var curve } => $"{m_proxy.Element.UniqueId}:{StableHash.Compute($"{curve.Start}{curve.End}") % 10_000}:LINEAR",
            Curve { m_proxy.Curve: var curve } => $"{m_proxy.Element.UniqueId}:{StableHash.Compute($"{curve.Start}{curve.End}") % 10_000}:LINEAR",
            _ => m_proxy.Element.UniqueId
        };
    }
}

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
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace Autodesk.Revit.DB;

/// <summary>A part of the geometry of an element.</summary>
public abstract class GeometryObject : APIObject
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

    public IEnumerator<GeometryObject> GetEnumerator() => new GeometryObject[] { new Solid(m_proxy.Element, m_proxy.Solid) }.AsEnumerable().GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>A closed body.</summary>
public class Solid : GeometryObject
{
    internal new readonly (SampleElement Element, SampleSolid Solid) m_proxy;

    internal Solid(SampleElement element, SampleSolid solid) : base(element)
    {
        m_proxy = (element, solid);
    }

    public double Volume => SampleGeometry.ToCubicFeet(m_proxy.Solid.Volume);
    public FaceArray Faces => new([.. m_proxy.Solid.Faces.Select(face => Face.Create(m_proxy.Element, face))]);
    public EdgeArray Edges => new([.. m_proxy.Solid.Edges.Select(edge => new Edge(m_proxy.Element, edge))]);
    public BoundingBoxXYZ GetBoundingBox() => new(m_proxy.Solid.Box);
}

/// <summary>The faces of a body.</summary>
public class FaceArray(Face[] faces) : APIObject, IEnumerable
{
    internal readonly Face[] m_proxy = faces;
    public int Size => m_proxy.Length;
    public IEnumerator GetEnumerator() => m_proxy.GetEnumerator();
}

/// <summary>The edges of a body.</summary>
public class EdgeArray(Edge[] edges) : APIObject, IEnumerable
{
    internal readonly Edge[] m_proxy = edges;
    public int Size => m_proxy.Length;
    public IEnumerator GetEnumerator() => m_proxy.GetEnumerator();
}

/// <summary>An edge between two faces.</summary>
public class Edge : GeometryObject
{
    internal new readonly (SampleElement Element, SpaceCurve Curve) m_proxy;

    internal Edge(SampleElement element, SpaceCurve curve) : base(element)
    {
        m_proxy = (element, curve);
    }

    public double ApproximateLength => SampleGeometry.ToFeet(m_proxy.Curve.Length);
    public Reference Reference => new(m_proxy.Element, this);
    public Curve AsCurve() => Curve.Create(m_proxy.Curve, m_proxy.Element);
    public IList<XYZ> Tessellate() => [.. m_proxy.Curve.Points.Select(SampleGeometry.CreatePoint)];
}

/// <summary>A face of a body.</summary>
public abstract class Face : GeometryObject
{
    internal new readonly (SampleElement Element, SolidFace Face) m_proxy;

    private protected Face(SampleElement element, SolidFace face) : base(element)
    {
        m_proxy = (element, face);
    }

    public double Area => SampleGeometry.ToSquareFeet(m_proxy.Face.Area);
    public Reference Reference => new(m_proxy.Element, this);
    public IList<CurveLoop> GetEdgesAsCurveLoops() => [.. m_proxy.Face.Loops.Select(static loop => new CurveLoop(loop))];
    public BoundingBoxUV GetBoundingBox() => new(SampleGeometry.ToFeet(m_proxy.Face.Loops[0][0].Length), SampleGeometry.ToFeet(m_proxy.Face.Loops[0][1].Length));
    public Mesh Triangulate() => new(m_proxy.Face);
    public XYZ Evaluate(UV @params) => SampleGeometry.CreatePoint(m_proxy.Face.Loops[0][0].Start) + SampleGeometry.CreateDirection(m_proxy.Face.XVector) * @params.U + SampleGeometry.CreateDirection(m_proxy.Face.YVector) * @params.V;
    public XYZ ComputeNormal(UV point) => SampleGeometry.CreateDirection(m_proxy.Face.Normal);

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

    public XYZ Origin => SampleGeometry.CreatePoint(m_proxy.Face.Loops[0][0].Start);
    public XYZ FaceNormal => SampleGeometry.CreateDirection(m_proxy.Face.Normal);
    public XYZ XVector => SampleGeometry.CreateDirection(m_proxy.Face.XVector);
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
    internal new readonly (XYZ[] Vertices, int[] Triangles) m_proxy;

    internal Mesh(SolidFace face) : base(element: null)
    {
        var vertices = face.Triangles.Distinct().ToArray();
        m_proxy = ([.. vertices.Select(SampleGeometry.CreatePoint)], [.. face.Triangles.Select(point => Array.IndexOf(vertices, point))]);
    }

    public int NumTriangles => m_proxy.Triangles.Length / 3;
    public IList<XYZ> Vertices => m_proxy.Vertices;
    public DistributionOfNormals DistributionOfNormals => DistributionOfNormals.OnePerFace;
    public XYZ GetNormal(int idx) => (GetVertex(1) - GetVertex(0)).CrossProduct(GetVertex(2) - GetVertex(0)).Normalize();
    [SpecialName] public MeshTriangle get_Triangle(int idx) => new(this, idx);
    private XYZ GetVertex(int corner) => m_proxy.Vertices[m_proxy.Triangles[corner]];
}

/// <summary>A triangle of a mesh.</summary>
public class MeshTriangle
{
    internal readonly (Mesh Mesh, int Index) m_proxy;

    internal MeshTriangle(Mesh mesh, int index)
    {
        m_proxy = (mesh, index);
    }

    [SpecialName] public uint get_Index(int idx) => (uint)m_proxy.Mesh.m_proxy.Triangles[m_proxy.Index * 3 + idx];
}

/// <summary>A reference to an element or to a part of its geometry.</summary>
public class Reference : APIObject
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
    public Reference CreateLinkReference(RevitLinkInstance revitLinkInstance) => new(m_proxy.Element, m_proxy.Geometry, revitLinkInstance.m_proxy);

    public string ConvertToStableRepresentation(Document document) => m_proxy.Geometry switch
    {
        Face { m_proxy.Face.Name: var name } => $"{m_proxy.Element.UniqueId}:{StableHash.Compute(name) % 10_000}:SURFACE",
        Edge { m_proxy.Curve: var curve } => $"{m_proxy.Element.UniqueId}:{StableHash.Compute($"{curve.Start}{curve.End}") % 10_000}:LINEAR",
        Curve { m_proxy.Curve: var curve } => $"{m_proxy.Element.UniqueId}:{StableHash.Compute($"{curve.Start}{curve.End}") % 10_000}:LINEAR",
        _ => m_proxy.Element.UniqueId
    };
}

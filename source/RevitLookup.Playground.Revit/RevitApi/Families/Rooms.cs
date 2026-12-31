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

using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace Autodesk.Revit.DB
{
    /// <summary>A room, a space, or an area.</summary>
    public abstract class SpatialElement : Element
    {
        internal new readonly SampleRoom m_proxy;

        private protected SpatialElement(SampleRoom record) : base(record)
        {
            m_proxy = record;
        }

        public double Area => SampleGeometry.ToSquareFeet(m_proxy.Solid.Section.Area);
        public IList<IList<BoundarySegment>> GetBoundarySegments(SpatialElementBoundaryOptions options) => [.. m_proxy.Solid.Section.Loops.Select(loop => (IList<BoundarySegment>)[.. loop.Select(curve => new BoundarySegment(m_proxy.Solid.Frame.Place(curve)))])];
    }

    /// <summary>The line of the walls that bounds a room.</summary>
    public class SpatialElementBoundaryOptions;

    /// <summary>A part of the boundary of a room.</summary>
    public class BoundarySegment : IDisposable
    {
        internal readonly SpaceCurve m_proxy;

        internal BoundarySegment(SpaceCurve curve)
        {
            m_proxy = curve;
        }

        public ElementId ElementId => ElementId.InvalidElementId;
        public Curve GetCurve() => Curve.Create(m_proxy, element: null);
        public void Dispose() { }
    }
}

namespace Autodesk.Revit.DB.Architecture
{
    /// <summary>A room.</summary>
    public class Room : SpatialElement
    {
        internal Room(SampleRoom record) : base(record)
        {
        }

        public GeometryElement ClosedShell => new(m_proxy, m_proxy.Solid);
    }
}

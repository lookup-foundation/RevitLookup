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

        public string Number { get => m_proxy.Read(SampleCategory.GetRoomNumber(m_proxy.Index)); set => m_proxy.Set(value); }
        public double Area => SampleGeometry.ToSquareFeet(m_proxy.Solid.Section.Area);
        public double Perimeter => SampleGeometry.ToFeet(m_proxy.Solid.Section.Perimeter);
        public Level? Level => m_proxy.FindLevel()?.Object as Level;
        public SpatialElementType SpatialElementType => SpatialElementType.Room;
        public XYZ GetDefaultLocation() => SampleGeometry.CreatePoint(m_proxy.Geometry!.Position!.Value);
        public IList<IList<BoundarySegment>> GetBoundarySegments(SpatialElementBoundaryOptions options) => [.. m_proxy.Solid.Section.Loops.Select(loop => (IList<BoundarySegment>)[.. loop.Select(curve => new BoundarySegment(m_proxy.Solid.Frame.Place(curve)))])];
    }

    /// <summary>The line of the walls that bounds a room.</summary>
    public class SpatialElementBoundaryOptions
    {
        internal (SpatialElementBoundaryLocation Location, bool StoreFreeBoundaryFaces) m_proxy;
        public SpatialElementBoundaryLocation SpatialElementBoundaryLocation { get => m_proxy.Location; set => m_proxy.Location = value; }
        public bool StoreFreeBoundaryFaces { get => m_proxy.StoreFreeBoundaryFaces; set => m_proxy.StoreFreeBoundaryFaces = value; }
    }

    /// <summary>A part of the boundary of a room.</summary>
    public class BoundarySegment : IDisposable
    {
        internal readonly SpaceCurve m_proxy;

        internal BoundarySegment(SpaceCurve curve)
        {
            m_proxy = curve;
        }

        public ElementId ElementId => ElementId.InvalidElementId;
        public ElementId LinkElementId => ElementId.InvalidElementId;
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

        public double Volume => SampleGeometry.ToCubicFeet(m_proxy.Solid.Volume);
        public double UnboundedHeight => SampleGeometry.ToFeet(m_proxy.Solid.Length);
        public double BaseOffset { get => m_proxy.Read(0d); set => m_proxy.Set(value); }
        public Level? UpperLimit => Level;
        public GeometryElement ClosedShell => new(m_proxy, m_proxy.Solid);
        public bool IsPointInRoom(XYZ point) => m_proxy.Solid.Section.Contains(SampleGeometry.ToPlanPoint(point));
    }
}

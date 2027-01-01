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

        private protected SpatialElement(SampleRoom element) : base(element)
        {
            m_proxy = element;
        }

        public double Area => GeometryConverter.ToSquareFeet(m_proxy.Solid.Section.Area);
    }
}

namespace Autodesk.Revit.DB.Architecture
{
    /// <summary>A room.</summary>
    public class Room : SpatialElement
    {
        internal Room(SampleRoom element) : base(element)
        {
        }

        public GeometryElement ClosedShell => new(m_proxy, m_proxy.Solid);
    }
}

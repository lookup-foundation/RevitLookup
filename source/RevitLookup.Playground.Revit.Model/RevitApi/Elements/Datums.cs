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

using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace Autodesk.Revit.DB;

/// <summary>A storey of the building.</summary>
public class Level : Element
{
    internal Level(SampleElement element) : base(element)
    {
    }

    public double Elevation { get => m_proxy.Read(GeometryConverter.ToFeet(BuildingLayout.Levels[m_proxy.Index].ElevationMeters)); set => m_proxy.Set(value); }
}

/// <summary>A grid line.</summary>
public class Grid : Element
{
    internal Grid(SampleElement element) : base(element)
    {
    }

    public Curve Curve => Curve.Create(m_proxy.Geometry!.Axis!, element: null);
}

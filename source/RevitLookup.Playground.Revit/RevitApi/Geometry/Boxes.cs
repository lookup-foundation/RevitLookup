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

using RevitLookup.Playground.Revit.Model.Geometry;

namespace Autodesk.Revit.DB;

/// <summary>A box in the space of the model.</summary>
public class BoundingBoxXYZ : APIObject
{
    internal readonly ElementBox m_proxy;

    internal BoundingBoxXYZ(ElementBox box)
    {
        m_proxy = box;
    }

    public XYZ Min => SampleGeometry.CreatePoint(m_proxy.Minimum);
    public XYZ Max => SampleGeometry.CreatePoint(m_proxy.Maximum);
}

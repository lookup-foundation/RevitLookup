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

namespace Autodesk.Revit.DB;

/// <summary>The selection of the geometry of an element.</summary>
public class Options : APIObject
{
    internal (ViewDetailLevel DetailLevel, bool ComputeReferences) m_proxy = (ViewDetailLevel.Medium, false);

    public ViewDetailLevel DetailLevel { get => m_proxy.DetailLevel; set => m_proxy.DetailLevel = value; }
    public bool ComputeReferences { get => m_proxy.ComputeReferences; set => m_proxy.ComputeReferences = value; }
}

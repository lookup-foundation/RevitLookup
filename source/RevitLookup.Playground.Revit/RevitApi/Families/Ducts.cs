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

namespace Autodesk.Revit.DB.Mechanical;

/// <summary>A duct.</summary>
public class Duct : MEPCurve
{
    internal Duct(SampleDuct record) : base(record)
    {
    }

    public DuctType? DuctType => m_proxy.ElementType?.Object as DuctType;
}

/// <summary>A type of a duct.</summary>
public class DuctType : MEPCurveType
{
    internal DuctType(SampleElement record) : base(record)
    {
    }
}

/// <summary>A system of ducts.</summary>
public class MechanicalSystem : MEPSystem
{
    internal MechanicalSystem(SampleElement record) : base(record)
    {
    }

    public bool IsWellConnected => m_proxy.CreateRandom("IsWellConnected").Bool(0.8f);
}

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
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace Autodesk.Revit.DB;

/// <summary>A curve of a mechanical, electrical, or plumbing system.</summary>
public abstract class MEPCurve : HostObject
{
    internal new readonly SampleDuct m_proxy;

    private protected MEPCurve(SampleDuct record) : base(record)
    {
        m_proxy = record;
    }

    public MEPSystem? MEPSystem => m_proxy.FindSystem()?.Object as MEPSystem;
    public Level? ReferenceLevel => m_proxy.FindLevel()?.Object as Level;
    public double LevelOffset => SampleGeometry.ToFeet(m_proxy.Geometry!.Axis!.Start.Z - m_proxy.Level!.ElevationMeters);
    public double Diameter => m_proxy.IsRound ? SampleGeometry.ToFeet(m_proxy.Width) : throw new InvalidOperationException("The MEP curve's shape is not round.");
    public double Width => m_proxy.IsRound ? throw new InvalidOperationException("The MEP curve's shape is not rectangular.") : SampleGeometry.ToFeet(m_proxy.Width);
    public double Height => m_proxy.IsRound ? throw new InvalidOperationException("The MEP curve's shape is not rectangular.") : SampleGeometry.ToFeet(m_proxy.Height);
}

/// <summary>A type of a curve of a system.</summary>
public abstract class MEPCurveType : HostObjAttributes
{
    private protected MEPCurveType(SampleElement record) : base(record)
    {
    }

    public ConnectorProfileType Shape => m_proxy.Name == DuctLayout.RoundType ? ConnectorProfileType.Round : ConnectorProfileType.Rectangular;
    public double Roughness { get => m_proxy.Read(0.0003); set => m_proxy.Set(value); }
    public FamilySymbol? Elbow => null;
}

/// <summary>A mechanical, electrical, or plumbing system.</summary>
public abstract class MEPSystem : Element
{
    private protected MEPSystem(SampleElement record) : base(record)
    {
    }
}

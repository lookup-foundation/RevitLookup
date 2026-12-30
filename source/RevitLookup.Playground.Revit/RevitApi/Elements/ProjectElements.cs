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

using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Elements.Members;

namespace Autodesk.Revit.DB;

/// <summary>A stage of the construction.</summary>
public class Phase : Element
{
    internal Phase(SampleElement record) : base(record)
    {
    }
}

/// <summary>A variant of a part of the building.</summary>
public class DesignOption : Element
{
    internal DesignOption(SampleElement record) : base(record)
    {
    }

    public bool IsPrimary => m_proxy.Index == 0;
}

/// <summary>The description of the project.</summary>
public class ProjectInfo : Element
{
    internal ProjectInfo(SampleElement record) : base(record)
    {
    }

    public string Number { get => m_proxy.Read("2026-014"); set => m_proxy.Set(value); }
    public string Address { get => m_proxy.Read("1200 Market Street, Springfield"); set => m_proxy.Set(value); }
    public string Status { get => m_proxy.Read("Design Development"); set => m_proxy.Set(value); }
    public string? ClientName { get => m_proxy.Read<string?>(null); set => m_proxy.Set(value); }
}

/// <summary>A link to another document.</summary>
public class RevitLinkInstance : Element
{
    internal RevitLinkInstance(SampleElement record) : base(record)
    {
    }

    public Document? GetLinkDocument() => m_proxy.Document.GetLinkedDocument(m_proxy).Object;
}

/// <summary>A material of the building.</summary>
public class Material : Element
{
    internal Material(SampleElement record) : base(record)
    {
    }

    public string MaterialClass { get => m_proxy.Read(BuildingMaterials.All[m_proxy.Index].Class); set => m_proxy.Set(value); }
    public Color Color { get => m_proxy.Read(new Color(BuildingMaterials.All[m_proxy.Index].Color)); set => m_proxy.Set(value); }
    public Color SurfaceForegroundPatternColor { get => m_proxy.Read(MaterialValues.GetPatternColor(m_proxy, "SurfaceForeground")); set => m_proxy.Set(value); }
    public Color CutForegroundPatternColor { get => m_proxy.Read(MaterialValues.GetPatternColor(m_proxy, "CutForeground")); set => m_proxy.Set(value); }
    public ElementId CutForegroundPatternId { get => m_proxy.Read(MaterialValues.FindPattern(m_proxy, "CutForeground").ObjectId); set => m_proxy.Set(value); }
    public ElementId AppearanceAssetId => ProjectElement.GetAsset(m_proxy, "Appearance").ObjectId;
    public ElementId StructuralAssetId => MaterialValues.FindStructuralAsset(m_proxy).ObjectId;
    public int Transparency { get => m_proxy.Read(BuildingMaterials.All[m_proxy.Index].Transparency); set => m_proxy.Set(value); }
    public int Shininess { get => m_proxy.Read(m_proxy.CreateRandom("Shininess").Int(0, 128)); set => m_proxy.Set(value); }
    public bool UseRenderAppearanceForShading { get => m_proxy.Read(m_proxy.CreateRandom("UseRenderAppearanceForShading").Bool(0.4f)); set => m_proxy.Set(value); }
}

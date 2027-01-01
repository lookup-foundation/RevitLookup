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

namespace Autodesk.Revit.DB;

/// <summary>A link to another document.</summary>
public class RevitLinkInstance : Element
{
    internal RevitLinkInstance(SampleElement element) : base(element)
    {
    }

    public Document? GetLinkDocument()
    {
        return m_proxy.Document.GetLinkedDocument(m_proxy).Object;
    }
}

/// <summary>A material of the building.</summary>
public class Material : Element
{
    internal Material(SampleElement element) : base(element)
    {
    }

    public Color Color { get => m_proxy.Read(new Color(BuildingMaterials.All[m_proxy.Index].Color)); set => m_proxy.Set(value); }
}

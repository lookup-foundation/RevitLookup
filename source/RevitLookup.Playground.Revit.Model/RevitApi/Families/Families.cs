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

using Autodesk.Revit.DB.Architecture;
using RevitLookup.Playground.Revit.Model.Elements;

namespace Autodesk.Revit.DB;

/// <summary>A type of an element.</summary>
public class ElementType : Element
{
    internal ElementType(SampleElement element) : base(element)
    {
    }
}

/// <summary>A type of a loaded family.</summary>
public class FamilySymbol : ElementType
{
    internal FamilySymbol(SampleElement element) : base(element)
    {
    }
}

/// <summary>A loaded family.</summary>
public class Family : Element
{
    internal Family(ProjectElement element) : base(element)
    {
    }
}

/// <summary>An instance of a loaded family.</summary>
public class FamilyInstance : Element
{
    internal new readonly SampleFamilyInstance m_proxy;

    internal FamilyInstance(SampleFamilyInstance element) : base(element)
    {
        m_proxy = element;
    }

    public FamilySymbol? Symbol { get => m_proxy.ElementType?.Object as FamilySymbol; set => m_proxy.Set(value?.m_proxy, nameof(SampleElement.ElementType)); }
    public Room? Room => m_proxy.FindRoom()?.Object as Room;
}

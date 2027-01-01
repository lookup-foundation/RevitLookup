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
using ArgumentException = Autodesk.Revit.Exceptions.ArgumentException;

namespace Autodesk.Revit.DB;

/// <summary>An element with openings, for example a wall or a floor.</summary>
public abstract class HostObject : Element
{
    private protected HostObject(SampleElement element) : base(element)
    {
    }

    public IList<ElementId> FindInserts(bool addRectOpenings, bool includeShadows, bool includeEmbeddedWalls, bool includeSharedEmbeddedInserts)
    {
        return m_proxy.Document.GetOpenings(m_proxy).Select(static opening => opening.ObjectId).ToList();
    }
}

/// <summary>The faces of the hosts.</summary>
public static class HostObjectUtils
{
    public static IList<Reference> GetTopFaces(HostObject hostObject)
    {
        return hostObject is Floor ? CreateReferences(hostObject, "Top") : throw new ArgumentException("The host object is not a roof, a floor, or a ceiling.");
    }

    private static IList<Reference> CreateReferences(HostObject hostObject, string faceName)
    {
        return [.. hostObject.m_proxy.Geometry!.Solid!.Faces.Where(face => face.Name == faceName).Select(face => new Reference(hostObject.m_proxy, Face.Create(hostObject.m_proxy, face)))];
    }
}

/// <summary>The type of a host with layers.</summary>
public abstract class HostObjAttributes : ElementType
{
    private protected HostObjAttributes(SampleElement element) : base(element)
    {
    }

    public CompoundStructure? GetCompoundStructure()
    {
        return CompoundStructure.Create(m_proxy);
    }
}

/// <summary>The layers of a wall or a floor.</summary>
public class CompoundStructure
{
    internal readonly SampleElement m_proxy;

    private CompoundStructure(SampleElement elementType)
    {
        m_proxy = elementType;
    }

    public int LayerCount => TypeConstructions.GetLayers(m_proxy.Name).Count;

    internal static CompoundStructure? Create(SampleElement elementType)
    {
        return TypeConstructions.GetLayers(elementType.Name).Count == 0 ? null : new CompoundStructure(elementType);
    }
}

/// <summary>A floor.</summary>
public class Floor : HostObject
{
    internal new readonly SampleFloor m_proxy;

    internal Floor(SampleFloor element) : base(element)
    {
        m_proxy = element;
    }
}

/// <summary>A type of a floor.</summary>
public class FloorType : HostObjAttributes
{
    internal FloorType(SampleElement element) : base(element)
    {
    }
}

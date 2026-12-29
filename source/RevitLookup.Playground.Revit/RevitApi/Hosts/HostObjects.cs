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
using RevitLookup.Playground.Revit.Model.Geometry;
using ArgumentException = Autodesk.Revit.Exceptions.ArgumentException;

namespace Autodesk.Revit.DB;

/// <summary>An element with openings, for example a wall or a floor.</summary>
public abstract class HostObject : Element
{
    private protected HostObject(SampleElement record) : base(record)
    {
    }

    public IList<ElementId> FindInserts(bool addRectOpenings, bool includeShadows, bool includeEmbeddedWalls, bool includeSharedEmbeddedInserts) => m_proxy.Wait(() => m_proxy.Document.GetOpenings(m_proxy).Select(static opening => opening.ObjectId).ToList());
}

/// <summary>The faces of the hosts.</summary>
public static class HostObjectUtils
{
    public static IList<Reference> GetSideFaces(HostObject hostObject, ShellLayerType side) => hostObject is Wall ? CreateReferences(hostObject, side is ShellLayerType.Exterior ? "Exterior" : "Interior") : throw new ArgumentException("The host object is not a wall.");
    public static IList<Reference> GetTopFaces(HostObject hostObject) => hostObject is Floor ? CreateReferences(hostObject, "Top") : throw new ArgumentException("The host object is not a roof, a floor, or a ceiling.");
    public static IList<Reference> GetBottomFaces(HostObject hostObject) => hostObject is Floor ? CreateReferences(hostObject, "Bottom") : throw new ArgumentException("The host object is not a roof, a floor, or a ceiling.");
    private static IList<Reference> CreateReferences(HostObject hostObject, string faceName) => [.. hostObject.m_proxy.Geometry!.Solid!.Faces.Where(face => face.Name == faceName).Select(face => new Reference(hostObject.m_proxy, Face.Create(hostObject.m_proxy, face)))];
}

/// <summary>The type of a host with layers.</summary>
public abstract class HostObjAttributes : ElementType
{
    private protected HostObjAttributes(SampleElement record) : base(record)
    {
    }

    public CompoundStructure? GetCompoundStructure() => CompoundStructure.Create(m_proxy);
}

/// <summary>The layers of a wall or a floor.</summary>
public class CompoundStructure : IDisposable
{
    internal readonly (SampleElement Type, CompoundStructureLayer[] Layers) m_proxy;

    private CompoundStructure(SampleElement elementType, CompoundStructureLayer[] layers)
    {
        m_proxy = (elementType, layers);
    }

    public int LayerCount => m_proxy.Layers.Length;
    public EndCapCondition EndCap => m_proxy.Type.CreateRandom("EndCap").WeightedRandom([EndCapCondition.None, EndCapCondition.Exterior, EndCapCondition.Interior], [0.6f, 0.25f, 0.15f]);
    public double SampleHeight => throw new Exceptions.InvalidOperationException("This operation is valid only for vertically compound structures.");
    public int GetFirstCoreLayerIndex() => WallStructure.FindConstruction(m_proxy.Type.Name)!.FirstCoreLayer;
    public IList<CompoundStructureLayer> GetLayers() => m_proxy.Layers;
    public double GetWidth() => SampleGeometry.ToFeet(WallStructure.GetWidth(m_proxy.Type.Name) / 1000);
    public double GetLayerWidth(int layerIdx) => m_proxy.Layers[layerIdx].Width;
    public bool IsCoreLayer(int layerIdx) => WallStructure.FindConstruction(m_proxy.Type.Name) is { } construction && construction.FirstCoreLayer <= layerIdx && layerIdx <= construction.LastCoreLayer;
    public void Dispose() { }

    internal static CompoundStructure? Create(SampleElement elementType)
    {
        var layers = WallStructure.GetLayers(elementType.Name);
        return layers.Count == 0 ? null : new CompoundStructure(elementType, [.. layers.Select((layer, index) => new CompoundStructureLayer(elementType.Document, layer, index))]);
    }
}

/// <summary>A layer of a wall or a floor.</summary>
public class CompoundStructureLayer : IDisposable
{
    internal readonly (SampleDocument Document, ConstructionLayer Layer, int Index) m_proxy;

    internal CompoundStructureLayer(SampleDocument document, ConstructionLayer layer, int index)
    {
        m_proxy = (document, layer, index);
    }

    public int LayerId => m_proxy.Index;
    public double Width => SampleGeometry.ToFeet(m_proxy.Layer.WidthMillimeters / 1000);
    public MaterialFunctionAssignment Function => Enum.Parse<MaterialFunctionAssignment>(m_proxy.Layer.Function);
    public ElementId MaterialId => m_proxy.Document.FindMaterial(m_proxy.Layer.Material).ObjectId;
    public bool LayerCapFlag => Function is MaterialFunctionAssignment.Finish1 or MaterialFunctionAssignment.Finish2;
    public void Dispose() { }
}

/// <summary>A floor.</summary>
public class Floor : HostObject
{
    internal new readonly SampleFloor m_proxy;

    internal Floor(SampleFloor record) : base(record)
    {
        m_proxy = record;
    }

    public FloorType? FloorType => m_proxy.ElementType?.Object as FloorType;
    public ElementId SketchId => ProjectElement.GetSketch(m_proxy).ObjectId;
    public double SpanDirectionAngle => m_proxy.SpanDirection;
}

/// <summary>A type of a floor.</summary>
public class FloorType : HostObjAttributes
{
    internal FloorType(SampleElement record) : base(record)
    {
    }

    public bool IsFoundationSlab => false;
}

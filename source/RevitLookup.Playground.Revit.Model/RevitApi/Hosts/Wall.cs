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

using Autodesk.Revit.DB.Structure;
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Elements.Members;
using RevitLookup.Playground.Revit.Model.Geometry;
using ArgumentException = Autodesk.Revit.Exceptions.ArgumentException;

namespace Autodesk.Revit.DB;

/// <summary>A wall.</summary>
public class Wall : HostObject
{
    internal new readonly SampleWall m_proxy;

    internal Wall(SampleWall element) : base(element)
    {
        m_proxy = element;
    }

    public WallType? WallType { get => m_proxy.ElementType?.Object as WallType; set => m_proxy.Set(value?.m_proxy, nameof(SampleElement.ElementType)); }
    public double Width => m_proxy.Read(GeometryConverter.ToFeet(m_proxy.WidthMillimeters / 1000));
    public XYZ Orientation => GeometryConverter.CreateDirection(m_proxy.GetOrientation(m_proxy.Read(m_proxy.IsOriginallyFlipped, nameof(Flipped))));
    public bool Flipped => m_proxy.Read(m_proxy.IsOriginallyFlipped);
    public WallCrossSection CrossSection { get => m_proxy.Read(m_proxy.SlantAngle == 0 ? WallCrossSection.Vertical : WallCrossSection.SingleSlanted); set => m_proxy.Set(value); }
    public StructuralWallUsage StructuralUsage { get => m_proxy.Read((StructuralWallUsage)m_proxy.StructuralUsage); set => m_proxy.Set(value); }
    public CurtainGrid? CurtainGrid => m_proxy.Construction.Kind is ConstructionKind.Curtain ? new CurtainGrid(m_proxy) : null;
    public ElementId SketchId => m_proxy.FindSketch().ObjectId;
    public ElementId StackedWallOwnerId => m_proxy.StackedOwner.ObjectId;
    public bool IsStackedWall => m_proxy.Construction.Kind is ConstructionKind.Stacked;
    public bool IsStackedWallMember => m_proxy.StackedOwner is not null;

    public static bool IsValidTargetAttachment(Document doc, ElementId targetId)
    {
        return doc.GetElement(targetId) is Floor or Level;
    }

    public void Flip()
    {
        m_proxy.Set(!Flipped, nameof(Flipped));
    }

    public ElementId GetHostWallId()
    {
        return ElementId.InvalidElementId;
    }

    public IList<ElementId> GetStackedWallMemberIds()
    {
        return [.. m_proxy.StackedMembers.Select(static member => member.ObjectId)];
    }

    public bool IsWallCrossSectionValid(WallCrossSection wallCrossSection)
    {
        return wallCrossSection is WallCrossSection.Vertical || m_proxy.CanBeSlanted;
    }

    public IList<int> GetValidWrappingLocationIndices()
    {
        return [.. m_proxy.Construction.Layers.Index().Where(static layer => layer.Item.WidthMillimeters > 0).Select(static layer => layer.Index)];
    }

    public void AllowWrappingAtLocation(int locationIndex)
    {
        m_proxy.Set(true, $"{nameof(IsWrappingAtLocationAllowed)}/{locationIndex}");
    }

    public bool IsWrappingAtLocationAllowed(int locationIndex)
    {
        return m_proxy.Read(m_proxy.CreateRandom($"Wrapping/{locationIndex}").Bool(), $"{nameof(IsWrappingAtLocationAllowed)}/{locationIndex}");
    }

    public IList<ElementId> GetAttachmentIds(AttachmentLocation attachmentLocation)
    {
        return WallProperties.IsAttached(m_proxy, $"{attachmentLocation}") && m_proxy.FindLevel() is { } level ? [level.ObjectId] : [];
    }

    public void AddAttachment(ElementId targetId, AttachmentLocation attachmentLocation)
    {
        throw new ArgumentException("The target is not a floor, a roof, or a ceiling.");
    }
}

/// <summary>A type of a wall.</summary>
public class WallType : HostObjAttributes
{
    internal WallType(SampleElement element) : base(element)
    {
    }

    public WallKind Kind => Enum.Parse<WallKind>($"{WallConstructions.Find(m_proxy.Name)!.Kind}");
    public double Width => GeometryConverter.ToFeet(TypeConstructions.GetWidth(m_proxy.Name) / 1000);
}

/// <summary>The joins of the walls.</summary>
public static class WallUtils
{
    public static bool IsWallJoinAllowedAtEnd(Wall wall, int end)
    {
        return wall.m_proxy.Read(wall.m_proxy.CreateRandom($"JoinAllowed/{end}").Bool(0.93f), $"JoinAllowed/{end}");
    }

    public static void AllowWallJoinAtEnd(Wall wall, int end)
    {
        wall.m_proxy.Set(true, $"JoinAllowed/{end}");
    }
}

/// <summary>The lines and the panels of a curtain wall.</summary>
public class CurtainGrid
{
    internal readonly SampleWall m_proxy;

    internal CurtainGrid(SampleWall wall)
    {
        m_proxy = wall;
    }

    public int NumPanels => m_proxy.Document.GetPanels(m_proxy).Count();
    public int NumULines => CurtainPanelLayout.GetGrid(m_proxy).Rows - 1;
    public int NumVLines => CurtainPanelLayout.GetGrid(m_proxy).Columns - 1;
}

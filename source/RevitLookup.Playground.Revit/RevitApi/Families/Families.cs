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
using RevitLookup.Playground.Revit.Model.Elements.Members;
using RevitLookup.Playground.Revit.Model.Geometry;
using Autodesk.Revit.DB.Architecture;
using Autodesk.Revit.DB.Structure;
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace Autodesk.Revit.DB;

/// <summary>A type of an element.</summary>
public class ElementType : Element
{
    internal ElementType(SampleElement record) : base(record)
    {
    }

    public string FamilyName => FamilyNames.Get(m_proxy.Category, m_proxy.Name);
    public bool CanBeDeleted => m_proxy.CanBeDeleted;
    public ICollection<ElementId> GetSimilarTypes() => [.. m_proxy.Document.GetElementTypes(m_proxy.Category.Name).Select(static elementType => elementType.ObjectId)];
}

/// <summary>A type of a loaded family.</summary>
public class FamilySymbol : ElementType
{
    internal FamilySymbol(SampleElement record) : base(record)
    {
    }

    public Family Family => (Family)ProjectElement.GetFamily(m_proxy).Object;
    public bool IsActive => m_proxy.Read(true);
    public void Activate() => m_proxy.Set(true, nameof(IsActive));
}

/// <summary>A loaded family.</summary>
public class Family : Element
{
    internal new readonly ProjectElement m_proxy;

    internal Family(ProjectElement record) : base(record)
    {
        m_proxy = record;
    }

    public Category FamilyCategory => new(m_proxy.Document, m_proxy.FamilyType!.Category);
    public FamilyPlacementType FamilyPlacementType => FamilyInstanceValues.GetPlacementType(m_proxy.FamilyType!);
    public StructuralMaterialType StructuralMaterialType => FamilyInstanceValues.GetStructuralMaterialType(m_proxy.FamilyType!);
    public bool IsInPlace => false;
    public ISet<ElementId> GetFamilySymbolIds() => m_proxy.Document.GetElementTypes(m_proxy.FamilyType!.Category.Name).Where(symbol => FamilyNames.Get(symbol.Category, symbol.Name) == m_proxy.Name).Select(static symbol => symbol.ObjectId).ToHashSet();
}

/// <summary>An instance with a coordinate system.</summary>
public abstract class Instance : Element
{
    private protected Instance(SampleElement record) : base(record)
    {
    }

    public Transform GetTransform() => CreateTransform();
    private protected abstract Transform CreateTransform();
}

/// <summary>An instance of a loaded family.</summary>
public class FamilyInstance : Instance
{
    internal new readonly SampleFamilyInstance m_proxy;

    internal FamilyInstance(SampleFamilyInstance record) : base(record)
    {
        m_proxy = record;
    }

    public FamilySymbol? Symbol { get => m_proxy.ElementType?.Object as FamilySymbol; set => m_proxy.Set(value?.m_proxy, nameof(SampleElement.ElementType)); }
    public Element? Host => m_proxy.FindHost()?.Object;
    public double HostParameter => m_proxy.FindHost()?.Geometry!.Axis is { } axis && !m_proxy.IsPanel ? SampleGeometry.ToFeet(axis.GetDistance(m_proxy.Geometry!.Position!.Value)) : throw new InvalidOperationException("The family instance has no host.");
    public Room? Room => FamilyInstanceValues.FindRoom(m_proxy, Side.Center)?.Object as Room;
    public Room? FromRoom => FamilyInstanceValues.FindRoom(m_proxy, Side.From)?.Object as Room;
    public Room? ToRoom => FamilyInstanceValues.FindRoom(m_proxy, Side.To)?.Object as Room;
    public XYZ HandOrientation => SampleGeometry.CreateDirection(FamilyInstanceValues.GetHandOrientation(m_proxy));
    public XYZ FacingOrientation => SampleGeometry.CreateDirection(FamilyInstanceValues.GetFacingOrientation(m_proxy));
    public bool HandFlipped => m_proxy.IsHandFlipped;
    public bool FacingFlipped => m_proxy.IsFacingFlipped;
    public bool CanFlipHand => m_proxy.IsOpening;
    public bool Mirrored => FamilyInstanceValues.IsMirrored(m_proxy);
    public StructuralType StructuralType => m_proxy.Category.Name switch { "Structural Columns" => StructuralType.Column, "Structural Framing" => StructuralType.Beam, _ => StructuralType.NonStructural };
    public ElementId StructuralMaterialId => m_proxy.IsStructural ? m_proxy.Document.FindMaterial(MaterialSelection.GetStructuralMaterial(m_proxy.Name)).ObjectId : ElementId.InvalidElementId;
    private protected override Transform CreateTransform() => FamilyInstanceValues.CreateTransform(m_proxy);
    public ICollection<ElementId> GetSubComponentIds() => [];
    public XYZ GetSpatialElementCalculationPoint() => FamilyInstanceValues.HasCalculationPoint(m_proxy) ? GetTransform().Origin : throw new InvalidOperationException("The family instance has no spatial element calculation point.");
    public bool flipHand() => m_proxy.Flip(nameof(SampleFamilyInstance.IsHandFlipped));
    public bool flipFacing() => m_proxy.Flip(nameof(SampleFamilyInstance.IsFacingFlipped));
    public bool rotate() => m_proxy.Turn();
}

/// <summary>A panel of a curtain wall.</summary>
public class Panel : FamilyInstance
{
    internal Panel(SampleFamilyInstance record) : base(record)
    {
    }

    public PanelType? PanelType => m_proxy.ElementType?.Object as PanelType;
    public bool Lockable => true;
    public ElementId FindHostPanel() => ElementId.InvalidElementId;
}

/// <summary>A type of a curtain panel.</summary>
public class PanelType : FamilySymbol
{
    internal PanelType(SampleElement record) : base(record)
    {
    }
}

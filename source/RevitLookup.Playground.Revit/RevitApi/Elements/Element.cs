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

using System.Runtime.CompilerServices;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace Autodesk.Revit.DB;

/// <summary>An element of the sample model.</summary>
public class Element : IDisposable
{
    internal readonly SampleElement m_proxy;

    internal Element(SampleElement record)
    {
        m_proxy = record;
    }

    public string Name { get => m_proxy.DisplayName; set => m_proxy.Set(value); }
    public string UniqueId => m_proxy.UniqueId;
    public ElementId Id => m_proxy.ObjectId;
    public ElementId LevelId => m_proxy.FindLevel().ObjectId;
    public ElementId GroupId => ElementId.InvalidElementId;
    public Category? Category => m_proxy.Category.IsHidden ? null : new Category(m_proxy.Document, m_proxy.Category);
    public Document Document => m_proxy.Document.Object;
    public Location? Location => Location.Create(m_proxy);
    public ParameterSet Parameters => new(m_proxy.Parameters);
    public bool IsValidObject => m_proxy is { IsDeleted: false, Document.IsValid: true };
    public bool Pinned { get => m_proxy.Read(m_proxy.CreateRandom("Pinned").Bool(0.05f)); set => m_proxy.Set(value); }

    [IndexerName("Geometry")]
    public GeometryElement? this[Options options] => m_proxy.Geometry?.Solid is { } solid ? new GeometryElement(m_proxy, solid) : null;
    public ElementId GetTypeId() => m_proxy.ElementType.ObjectId;
    public Parameter? LookupParameter(string name) => m_proxy.Parameters.FirstOrDefault(parameter => parameter.Name == name)?.Object;
    public IList<Parameter> GetParameters(string name) => [.. m_proxy.Parameters.Where(parameter => parameter.Name == name).Select(static parameter => parameter.Object)];
    public IList<Parameter> GetOrderedParameters() => [.. m_proxy.Parameters.Where(static parameter => parameter.IsVisible).Select(static parameter => parameter.Object)];
    public IList<ElementId> GetDependentElements(ElementFilter? filter) => m_proxy.GetDependents().Prepend(m_proxy).Select(static element => element.ObjectId).ToList();
    public ICollection<ElementId> GetMaterialIds(bool returnPaintMaterials) => returnPaintMaterials ? [] : [.. m_proxy.GetMaterials().Select(static material => material.ObjectId)];
    public double GetMaterialArea(ElementId materialId, bool usePaintMaterial) => SampleGeometry.ToSquareFeet(m_proxy.CreateRandom($"GetMaterialArea/{materialId}").Double(0.5, 40));
    public GeometryObject? GetGeometryObjectFromReference(Reference reference) => reference.m_proxy.Geometry;
    public ExternalFileReference GetExternalFileReference() => throw new InvalidOperationException("This Element does not represent an external file.");
    public IList<Subelement> GetSubelements() => [];
    public bool DeleteSubelements(IList<Subelement> subelems) => throw new InvalidOperationException("The element has no subelements.");
    [SpecialName] public BoundingBoxXYZ? get_BoundingBox(View? view) => m_proxy.Geometry is { } geometry ? new BoundingBoxXYZ(geometry.Box) : null;
    [SpecialName] public Parameter? get_Parameter(BuiltInParameter parameterId) => m_proxy.Parameters.FirstOrDefault(parameter => parameter.Identifier == parameterId)?.Object;
    [SpecialName] public Parameter? get_Parameter(Guid guid) => m_proxy.Parameters.FirstOrDefault(parameter => parameter.Guid == guid)?.Object;
    public void Dispose() { }
}

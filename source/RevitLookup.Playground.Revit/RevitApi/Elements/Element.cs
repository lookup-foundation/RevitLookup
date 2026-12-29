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
using Autodesk.Revit.DB.ExtensibleStorage;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Elements.Members;
using RevitLookup.Playground.Revit.Model.Geometry;
using RevitLookup.Playground.Revit.Model.Session;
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

    public string Name
    {
        get
        {
            m_proxy.Document.Session.EnsureReadable(m_proxy);

            return m_proxy.DisplayName;
        }
        set => m_proxy.Set(value);
    }

    public string UniqueId => m_proxy.UniqueId;
    public Guid VersionGuid => Guid.Parse(StableHash.CreateGuid($"{m_proxy.Id}:VersionGuid"));
    public ElementId Id => m_proxy.ObjectId;
    public ElementId LevelId => m_proxy.FindLevel().ObjectId;
    public ElementId GroupId => IdentityValues.FindGroup(m_proxy).ObjectId;
    public ElementId AssemblyInstanceId => m_proxy.Wait(() => IdentityValues.FindAssembly(m_proxy).ObjectId);
    public ElementId CreatedPhaseId { get => m_proxy.Get(PhaseValues.FindCreatedPhase(m_proxy).ObjectId); set => m_proxy.Set(value); }
    public ElementId DemolishedPhaseId { get => m_proxy.Get(PhaseValues.FindDemolishedPhase(m_proxy).ObjectId); set => m_proxy.Set(value); }
    public WorksetId WorksetId => new(0);
    public Category? Category => m_proxy.Category.IsHidden ? null : new Category(m_proxy.Document, m_proxy.Category);
    public DesignOption? DesignOption => IdentityValues.FindDesignOption(m_proxy)?.Object as DesignOption;
    public Document Document => m_proxy.Document.Object;
    public Location? Location => m_proxy.Wait(() => Location.Create(m_proxy));
    public ParameterSet Parameters => m_proxy.Wait(() => new ParameterSet(m_proxy.Parameters));
    public ParameterMap ParametersMap => new(m_proxy.Parameters);
    public bool IsValidObject => m_proxy is { IsDeleted: false, Document.IsValid: true };
    public bool Pinned { get => m_proxy.Get(ElementValues.IsPinned(m_proxy)); set => m_proxy.Set(value); }

    [IndexerName("Geometry")]
    public GeometryElement? this[Options options] => m_proxy.Wait(() => m_proxy.Geometry?.Solid is { } solid ? new GeometryElement(m_proxy, solid) : null, "Geometry");

    public static ChangeType GetChangeTypeParameter(ElementId parameterId) => new(parameterId);
    public static ChangeType GetChangeTypeParameter(Parameter param) => new(param.Id);
    public ElementId GetTypeId() => m_proxy.ElementType.ObjectId;
    public ICollection<ElementId> GetValidTypes() => m_proxy.ElementType is null ? [] : [.. m_proxy.Document.GetElementTypes(m_proxy.Category.Name).Select(static elementType => elementType.ObjectId)];
    public Parameter? LookupParameter(string name) => m_proxy.Parameters.FirstOrDefault(parameter => parameter.Name == name)?.Object;
    public IList<Parameter> GetParameters(string name) => [.. m_proxy.Parameters.Where(parameter => parameter.Name == name).Select(static parameter => parameter.Object)];
    public IList<Parameter> GetOrderedParameters() => [.. m_proxy.Parameters.Where(static parameter => parameter.IsVisible).Select(static parameter => parameter.Object)];
    public IList<EvaluatedParameter> EvaluateParameterValues(ISet<ElementId> parameterIds) => [.. m_proxy.Parameters.Where(parameter => parameterIds.Contains(parameter.Id)).Select(static parameter => new EvaluatedParameter(parameter))];
    public IList<ElementId> GetDependentElements(ElementFilter? filter) => m_proxy.Wait(() => m_proxy.GetDependents().Prepend(m_proxy).Select(static element => element.ObjectId).ToList());
    public ICollection<ElementId> GetMaterialIds(bool returnPaintMaterials) => returnPaintMaterials ? [] : [.. m_proxy.GetMaterials().Select(static material => material.ObjectId)];
    public double GetMaterialArea(ElementId materialId, bool usePaintMaterial) => m_proxy.Wait(() => SampleGeometry.ToSquareFeet(m_proxy.CreateRandom($"GetMaterialArea/{materialId}").Double(0.5, 40)));
    public ElementOnPhaseStatus GetPhaseStatus(ElementId phaseId) => PhaseValues.GetStatus(m_proxy, m_proxy.Document.FindElement(phaseId.Value)?.Index ?? 0);
    public IList<Guid> GetEntitySchemaGuids() => [.. SchemaEntities.GetSchemas(m_proxy).Select(static schema => Guid.Parse(schema.Guid))];
    public Entity GetEntity(Schema schema) => m_proxy.Wait(() => new Entity(SchemaEntities.GetSchemas(m_proxy).Contains(schema.m_proxy) ? schema : null));
    public GeometryObject? GetGeometryObjectFromReference(Reference reference) => reference.m_proxy.Geometry;
    public ExternalFileReference GetExternalFileReference() => throw new InvalidOperationException("This Element does not represent an external file.");
    public bool CanBeHidden(View pView) => m_proxy.Geometry is not null;
    public bool IsHidden(View pView) => CanBeHidden(pView) && m_proxy.CreateRandom($"IsHidden/{pView.Id}").Bool(0.1f);
    public bool DeleteSubelements(IList<Subelement> subelems) => throw new InvalidOperationException("The element has no subelements.");
    [SpecialName] public BoundingBoxXYZ? get_BoundingBox(View? view) => m_proxy.Wait(() => m_proxy.Geometry is { } geometry ? new BoundingBoxXYZ(geometry.Box) : null, "BoundingBox");
    [SpecialName] public Parameter? get_Parameter(BuiltInParameter parameterId) => m_proxy.Parameters.FirstOrDefault(parameter => parameter.Identifier == parameterId)?.Object;
    [SpecialName] public Parameter? get_Parameter(Guid guid) => m_proxy.Parameters.FirstOrDefault(parameter => parameter.Guid == guid)?.Object;
    [SpecialName] public Parameter? get_Parameter(Definition definition) => m_proxy.Parameters.FirstOrDefault(parameter => parameter == definition.m_proxy)?.Object;
    public void Dispose() { }
}

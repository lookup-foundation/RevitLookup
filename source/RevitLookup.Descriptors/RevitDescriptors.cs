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

using System.Collections;
using Autodesk.Revit.ApplicationServices;
using Autodesk.Revit.DB.Electrical;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.DB.ExtensibleStorage;
using Autodesk.Revit.DB.ExternalService;
using Autodesk.Revit.DB.Lighting;
using Autodesk.Revit.DB.Mechanical;
using Autodesk.Revit.DB.Plumbing;
using Autodesk.Revit.DB.PointClouds;
using Autodesk.Revit.DB.Structure;
using Autodesk.Revit.DB.Visual;
using RevitLookup.Descriptors.Appearance;
using RevitLookup.Descriptors.ApplicationServices;
using RevitLookup.Descriptors.Documents;
using RevitLookup.Descriptors.Documents.Failures;
using RevitLookup.Descriptors.Documents.Links;
using RevitLookup.Descriptors.Documents.Printing;
using RevitLookup.Descriptors.Documents.Worksharing;
using RevitLookup.Descriptors.Elements;
using RevitLookup.Descriptors.Families;
using RevitLookup.Descriptors.Geometry;
using RevitLookup.Descriptors.Geometry.Curves;
using RevitLookup.Descriptors.Geometry.Solids;
using RevitLookup.Descriptors.Hosts;
using RevitLookup.Descriptors.Measurement;
using RevitLookup.Descriptors.Parameters;
using RevitLookup.Descriptors.Schedules;
using RevitLookup.Descriptors.Spaces;
using RevitLookup.Descriptors.Storage;
using RevitLookup.Descriptors.Structure;
using RevitLookup.Descriptors.Systems;
using RevitLookup.Descriptors.Views;
using CreationDocument = Autodesk.Revit.Creation.Document;

namespace RevitLookup.Descriptors;

/// <summary>
///     Represents the descriptors of the Revit API.
/// </summary>
/// <remarks>
///     The map describes the types of <c>RevitAPI.dll</c> and works in Revit without its interface.
///     The descriptors read the context of the decomposition as a <see cref="Document" />.
/// </remarks>
[PublicAPI]
public static class RevitDescriptors
{
    /// <summary>
    ///     Gets the map of the types that the library describes.
    /// </summary>
    /// <remarks>The types of .NET have a separate map: <c>DescriptorMap.Combine(SystemDescriptors.Default, RevitDescriptors.Default)</c> returns a map of both.</remarks>
    public static DescriptorMap Default { get; } = new DescriptorMapBuilder()
        // Common base types
        .Add<APIObject>(static _ => new ApiObjectDescriptor())
        .Add<IDisposable>(static _ => new DisposableDescriptor())
        .Add<IEnumerable>(static collection => new EnumerableDescriptor(collection))

        // Elements
        .Add<Element>(static element => new ElementDescriptor(element))
        .Add<ElementType>(static elementType => new ElementTypeDescriptor(elementType))
        .Add<ElementId>(static elementId => new ElementIdDescriptor(elementId))
        .Add<Category>(static category => new CategoryDescriptor(category))
        .Add<Subelement>(static subelement => new SubelementDescriptor(subelement))
        .Add<AssemblyInstance>(static assemblyInstance => new AssemblyInstanceDescriptor(assemblyInstance))
        .Add<CurveElement>(static curveElement => new CurveElementDescriptor(curveElement))
        .Add<Part>(static part => new PartDescriptor(part))
        .Add<PartMaker>(static partMaker => new PartMakerDescriptor(partMaker))
        .Add<BasePoint>(static basePoint => new BasePointDescriptor(basePoint))
        .Add<InternalOrigin>(static internalOrigin => new InternalOriginDescriptor(internalOrigin))
#if REVIT2022_OR_GREATER
        .Add<RevisionNumberingSequence>(static sequence => new RevisionNumberingSequenceDescriptor(sequence))
#endif

        // Host elements
        .Add<HostObject>(static hostObject => new HostObjectDescriptor(hostObject))
        .Add<HostObjAttributes>(static hostType => new HostObjectTypeDescriptor(hostType))
        .Add<Wall>(static wall => new WallDescriptor(wall))
        .Add<WallType>(static wallType => new WallTypeDescriptor(wallType))
        .Add<CompoundStructure>(static compoundStructure => new CompoundStructureDescriptor(compoundStructure))
        .Add<CompoundStructureLayer>(static layer => new CompoundStructureLayerDescriptor(layer))
        .Add<CurtainGrid>(static curtainGrid => new CurtainGridDescriptor(curtainGrid))
        .Add<Panel>(static panel => new PanelDescriptor(panel))

        // Families
        .Add<Family>(static family => new FamilyDescriptor(family))
        .Add<FamilySymbol>(static familySymbol => new FamilySymbolDescriptor(familySymbol))
        .Add<FamilyInstance>(static familyInstance => new FamilyInstanceDescriptor(familyInstance))
        .Add<FamilyManager>(static familyManager => new FamilyManagerDescriptor(familyManager))
        .Add<FamilySizeTableManager>(static manager => new FamilySizeTableManagerDescriptor(manager))
        .Add<FamilySizeTable>(static table => new FamilySizeTableDescriptor(table))
        .Add<FamilySizeTableColumn>(static column => new FamilySizeTableColumnDescriptor(column))
        .Add<LightFamily>(static lightFamily => new LightFamilyDescriptor(lightFamily))
        .Add<ReferencePoint>(static referencePoint => new ReferencePointDescriptor(referencePoint))

        // Parameters
        .Add<Parameter>(static parameter => new ParameterDescriptor(parameter))
        .Add<FamilyParameter>(static familyParameter => new FamilyParameterDescriptor(familyParameter))
        .Add<GlobalParameter>(static globalParameter => new GlobalParameterDescriptor(globalParameter))
#if REVIT2024_OR_GREATER
        .Add<EvaluatedParameter>(static parameter => new EvaluatedParameterDescriptor(parameter))
#endif
        .Add<Definition>(static definition => new DefinitionDescriptor(definition))
        .Add<ExternalDefinition>(static externalDefinition => new ExternalDefinitionDescriptor(externalDefinition))
        .Add<DefinitionFile>(static definitionFile => new DefinitionFileDescriptor(definitionFile))
        .Add<DefinitionGroup>(static definitionGroup => new DefinitionGroupDescriptor(definitionGroup))
        .Add<DefinitionBindingMapIterator>(static iterator => new DefinitionBindingMapIteratorDescriptor(iterator))

        // Extensible Storage
        .Add<Entity>(static entity => new EntityDescriptor(entity))
        .Add<Field>(static field => new FieldDescriptor(field))
        .Add<Schema>(static schema => new SchemaDescriptor(schema))

        // Units
        .Add<ForgeTypeId>(static typeId => new ForgeTypeIdDescriptor(typeId))
        .Add<GuidEnum>(static guidEnum => new GuidEnumDescriptor(guidEnum))
        .Add<Units>(static units => new UnitsDescriptor(units))

        // Appearance
        .Add<Material>(static material => new MaterialDescriptor(material))
        .Add<Color>(static color => new ColorDescriptor(color))
        .Add<AssetProperties>(static assetProperties => new AssetPropertiesDescriptor(assetProperties))
        .Add<AssetProperty>(static assetProperty => new AssetPropertyDescriptor(assetProperty))

        // Geometry
        .Add<XYZ>(static point => new XyzDescriptor(point))
        .Add<BoundingBoxXYZ>(static box => new BoundingBoxXyzDescriptor(box))
        .Add<GeometryObject>(static geometryObject => new GeometryObjectDescriptor(geometryObject))
        .Add<Reference>(static reference => new ReferenceDescriptor(reference))
        .Add<PointCloudFilter>(static _ => new PointCloudFilterDescriptor())
        .Add<Curve>(static curve => new CurveDescriptor(curve))
        .Add<CurveLoop>(static curveLoop => new CurveLoopDescriptor(curveLoop))
        .Add<LocationCurve>(static locationCurve => new LocationCurveDescriptor(locationCurve))
        .Add<Solid>(static solid => new SolidDescriptor(solid))
        .Add<Face>(static face => new FaceDescriptor(face))
        .Add<CylindricalFace>(static face => new CylindricalFaceDescriptor(face))
        .Add<Edge>(static edge => new EdgeDescriptor(edge))
        .Add<EdgeEndPoint>(static edgeEndPoint => new EdgeEndPointDescriptor(edgeEndPoint))
        .Add<Surface>(static surface => new SurfaceDescriptor(surface))
        .Add<Mesh>(static mesh => new MeshDescriptor(mesh))
        .Add<TriangulationInterface>(static triangulation => new TriangulationInterfaceDescriptor(triangulation))

        // Rooms, areas, and spaces
        .Add<SpatialElement>(static spatialElement => new SpatialElementDescriptor(spatialElement))
        .Add<BoundarySegment>(static boundarySegment => new BoundarySegmentDescriptor(boundarySegment))
        .Add<AreaVolumeSettings>(static settings => new AreaVolumeSettingsDescriptor(settings))

        // MEP systems
        .Add<MEPSystem>(static mepSystem => new MepSystemDescriptor(mepSystem))
        .Add<MEPSection>(static mepSection => new MepSectionDescriptor(mepSection))
        .Add<Duct>(static duct => new DuctDescriptor(duct))
        .Add<Pipe>(static pipe => new PipeDescriptor(pipe))
        .Add<Wire>(static wire => new WireDescriptor(wire))
        .Add<Connector>(static connector => new ConnectorDescriptor(connector))
        .Add<ConnectorManager>(static connectorManager => new ConnectorManagerDescriptor(connectorManager))

        // Structure
        .Add<Rebar>(static rebar => new RebarDescriptor(rebar))
        .Add<RebarShape>(static rebarShape => new RebarShapeDescriptor(rebarShape))
        .Add<StructuralSettings>(static structuralSettings => new StructuralSettingsDescriptor(structuralSettings))
        .Add<AnalyticalLinkType>(static analyticalLinkType => new AnalyticalLinkTypeDescriptor(analyticalLinkType))

        // Views
        .Add<View>(static view => new ViewDescriptor(view))
        .Add<ViewSheet>(static sheet => new ViewSheetDescriptor(sheet))
        .Add<ElevationMarker>(static elevationMarker => new ElevationMarkerDescriptor(elevationMarker))
        .Add<SunAndShadowSettings>(static settings => new SunAndShadowSettingsDescriptor(settings))
        .Add<PlanViewRange>(static viewRange => new PlanViewRangeDescriptor(viewRange))
        .Add<IndependentTag>(static tag => new IndependentTagDescriptor(tag))
        .Add<DatumPlane>(static datumPlane => new DatumPlaneDescriptor(datumPlane))

        // Schedules
        .Add<ViewSchedule>(static viewSchedule => new ViewScheduleDescriptor(viewSchedule))
        .Add<TableView>(static tableView => new TableViewDescriptor(tableView))
        .Add<TableData>(static tableData => new TableDataDescriptor(tableData))
        .Add<TableSectionData>(static section => new TableSectionDataDescriptor(section))
        .Add<ScheduleDefinition>(static scheduleDefinition => new ScheduleDefinitionDescriptor(scheduleDefinition))
        .Add<SchedulableField>(static field => new SchedulableFieldDescriptor(field))

        // Documents
        .Add<Application>(static application => new ApplicationDescriptor(application))
        .Add<Document>(static document => new DocumentDescriptor(document))
        .Add<CreationDocument>(static _ => new DocumentCreationDescriptor())
        .Add<DocumentChangedEventArgs>(static eventArgs => new DocumentChangedEventArgsDescriptor(eventArgs))
        .Add<ModelPath>(static modelPath => new ModelPathDescriptor(modelPath))
        .Add<Workset>(static workset => new WorksetDescriptor(workset))
        .Add<WorksetTable>(static worksetTable => new WorksetTableDescriptor(worksetTable))
        .Add<PrintManager>(static printManager => new PrintManagerDescriptor(printManager))
        .Add<PaperSize>(static paperSize => new PaperSizeDescriptor(paperSize))
        .Add<City>(static city => new CityDescriptor(city))
        .Add<UpdaterInfo>(static info => new UpdaterInfoDescriptor(info))
        .Add<PerformanceAdviser>(static adviser => new PerformanceAdviserDescriptor(adviser))
        .Add<PerformanceAdviserRuleId>(static ruleId => new PerformanceAdviserRuleIdDescriptor(ruleId))
        .Add<RevitLinkType>(static linkType => new RevitLinkTypeDescriptor(linkType))
        .Add<ExternalResourceReference>(static reference => new ExternalResourceReferenceDescriptor(reference))
        .Add<ExternalResourceType>(static resourceType => new ExternalResourceTypeDescriptor(resourceType))
        .Add<ExternalService>(static service => new ExternalServiceDescriptor(service))
        .Add<FailureMessage>(static message => new FailureMessageDescriptor(message))
        .Add<FailureDefinitionAccessor>(static definitionAccessor => new FailureDefinitionAccessorDescriptor(definitionAccessor))
        .Build();
}

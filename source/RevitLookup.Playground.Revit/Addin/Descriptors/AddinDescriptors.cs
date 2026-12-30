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
using System.Windows.Media.Imaging;
using Autodesk.Revit.DB.Events;
using Autodesk.Revit.DB.ExtensibleStorage;
using Autodesk.Revit.DB.ExternalService;
using Autodesk.Revit.UI;
using LookupEngine.Descriptors;
using RevitLookup.Descriptors.Appearance;
using RevitLookup.Descriptors.Commands;
using RevitLookup.Descriptors.Documents;
using RevitLookup.Descriptors.Documents.Failures;
using RevitLookup.Descriptors.Documents.Links;
using RevitLookup.Descriptors.Elements;
using RevitLookup.Descriptors.Geometry;
using RevitLookup.Descriptors.Geometry.Curves;
using RevitLookup.Descriptors.Geometry.Solids;
using RevitLookup.Descriptors.Hosts;
using RevitLookup.Descriptors.Measurement;
using RevitLookup.Descriptors.Parameters;
using RevitLookup.Descriptors.Ribbon;
using RevitLookup.Descriptors.Spaces;
using RevitLookup.Descriptors.Storage;
using RevitLookup.Descriptors.Views;
using RevitLookup.Descriptors.Wpf;
using RevitLookup.Playground.Revit.Samples;
using MediaColor = System.Windows.Media.Color;
using RibbonItem = Autodesk.Windows.RibbonItem;
using RibbonPanel = Autodesk.Windows.RibbonPanel;
using RibbonTab = Autodesk.Windows.RibbonTab;

namespace RevitLookup.Descriptors;

/// <summary>
///     Selects the descriptors of the sample classes.
/// </summary>
internal static class AddinDescriptors
{
    /// <summary>
    ///     Gets the descriptors of .NET and of the sample classes.
    /// </summary>
    public static DescriptorMap Default { get; } = DescriptorMap.Combine(SystemDescriptors.Default, new DescriptorMapBuilder()
        // Common base types
        .Add<APIObject>(static _ => new ApiObjectDescriptor())
        .Add<IDisposable>(static _ => new DisposableDescriptor())
        .Add<IEnumerable>(static collection => new EnumerableDescriptor(collection))
        // Elements
        .Add<Element>(static element => new ElementDescriptor(element))
        .Add<ElementId>(static elementId => new ElementIdDescriptor(elementId))
        .Add<Category>(static category => new CategoryDescriptor(category))
        .Add<HostObject>(static hostObject => new HostObjectDescriptor(hostObject))
        .Add<HostObjAttributes>(static hostType => new HostObjectTypeDescriptor(hostType))
        .Add<Wall>(static wall => new WallDescriptor(wall))
        .Add<WallType>(static wallType => new WallTypeDescriptor(wallType))
        .Add<CompoundStructure>(static compoundStructure => new CompoundStructureDescriptor(compoundStructure))
        .Add<CompoundStructureLayer>(static layer => new CompoundStructureLayerDescriptor(layer))
        .Add<SpatialElement>(static spatialElement => new SpatialElementDescriptor(spatialElement))
        .Add<BoundarySegment>(static boundarySegment => new BoundarySegmentDescriptor(boundarySegment))
        .Add<Material>(static material => new MaterialDescriptor(material))
        .Add<DatumPlane>(static datumPlane => new DatumPlaneDescriptor(datumPlane))
        .Add<ViewSheet>(static sheet => new ViewSheetDescriptor(sheet))
        // Values of the elements
        .Add<Parameter>(static parameter => new ParameterDescriptor(parameter))
        .Add<EvaluatedParameter>(static parameter => new EvaluatedParameterDescriptor(parameter))
        .Add<Definition>(static definition => new DefinitionDescriptor(definition))
        .Add<Units>(static units => new UnitsDescriptor(units))
        .Add<Color>(static color => new ColorDescriptor(color))
        .Add<MediaColor>(static color => new MediaColorDescriptor(color))
        .Add<BitmapSource>(static image => new ImageDescriptor(image))
        // Geometry
        .Add<XYZ>(static point => new XyzDescriptor(point))
        .Add<BoundingBoxXYZ>(static box => new BoundingBoxXyzDescriptor(box))
        .Add<GeometryObject>(static geometryObject => new GeometryObjectDescriptor(geometryObject))
        .Add<Reference>(static reference => new ReferenceDescriptor(reference))
        .Add<Curve>(static curve => new CurveDescriptor(curve))
        .Add<CurveLoop>(static curveLoop => new CurveLoopDescriptor(curveLoop))
        .Add<LocationCurve>(static locationCurve => new LocationCurveDescriptor(locationCurve))
        .Add<Solid>(static solid => new SolidDescriptor(solid))
        .Add<Face>(static face => new FaceDescriptor(face))
        .Add<CylindricalFace>(static face => new CylindricalFaceDescriptor(face))
        .Add<Edge>(static edge => new EdgeDescriptor(edge))
        .Add<Mesh>(static mesh => new MeshDescriptor(mesh))
        // Application
        .Add<Document>(static document => new DocumentDescriptor(document))
        .Add<DocumentChangedEventArgs>(static eventArgs => new DocumentChangedEventArgsDescriptor(eventArgs))
        .Add<RevitCommandId>(static commandId => new RevitCommandIdDescriptor(commandId))
        .Add<RibbonItem>(static item => new RibbonItemDescriptor(item))
        .Add<RibbonPanel>(static panel => new RibbonPanelDescriptor(panel))
        .Add<RibbonTab>(static tab => new RibbonTabDescriptor(tab))
        .Add<PerformanceAdviserRuleId>(static ruleId => new PerformanceAdviserRuleIdDescriptor(ruleId))
        .Add<FailureMessage>(static message => new FailureMessageDescriptor(message))
        .Add<UpdaterInfo>(static info => new UpdaterInfoDescriptor(info))
        .Add<Schema>(static schema => new SchemaDescriptor(schema))
        .Add<Field>(static field => new FieldDescriptor(field))
        .Add<ExternalService>(static service => new ExternalServiceDescriptor(service))
        .Build(), SampleDescriptors.Default);
}

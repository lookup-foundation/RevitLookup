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

namespace RevitLookup.Architecture.Tests.Descriptors;

/// <summary>
///     Contains the types that the map of RevitLookup 2027.0.4 describes.
/// </summary>
/// <remarks>LookupEngine describes the other types of this map: <see cref="string" />, <see cref="bool" />, and <see cref="Exception" />.</remarks>
internal static class ReleasedTypes
{
    /// <summary>
    ///     The types of <c>RevitAPI.dll</c> and the interfaces of .NET that these types implement.
    /// </summary>
    private static readonly string[] RevitApiTypes =
    [
        "Autodesk.Revit.ApplicationServices.Application",
        "Autodesk.Revit.Creation.Document",
        "Autodesk.Revit.DB.APIObject",
        "Autodesk.Revit.DB.AreaVolumeSettings",
        "Autodesk.Revit.DB.AssemblyInstance",
        "Autodesk.Revit.DB.BasePoint",
        "Autodesk.Revit.DB.BoundarySegment",
        "Autodesk.Revit.DB.BoundingBoxXYZ",
        "Autodesk.Revit.DB.Category",
        "Autodesk.Revit.DB.City",
        "Autodesk.Revit.DB.Color",
        "Autodesk.Revit.DB.CompoundStructure",
        "Autodesk.Revit.DB.CompoundStructureLayer",
        "Autodesk.Revit.DB.Connector",
        "Autodesk.Revit.DB.ConnectorManager",
        "Autodesk.Revit.DB.CurtainGrid",
        "Autodesk.Revit.DB.Curve",
        "Autodesk.Revit.DB.CurveElement",
        "Autodesk.Revit.DB.CurveLoop",
        "Autodesk.Revit.DB.CylindricalFace",
        "Autodesk.Revit.DB.DatumPlane",
        "Autodesk.Revit.DB.Definition",
        "Autodesk.Revit.DB.DefinitionBindingMapIterator",
        "Autodesk.Revit.DB.DefinitionFile",
        "Autodesk.Revit.DB.DefinitionGroup",
        "Autodesk.Revit.DB.Document",
        "Autodesk.Revit.DB.Edge",
        "Autodesk.Revit.DB.EdgeEndPoint",
        "Autodesk.Revit.DB.Electrical.Wire",
        "Autodesk.Revit.DB.Element",
        "Autodesk.Revit.DB.ElementId",
        "Autodesk.Revit.DB.ElementType",
        "Autodesk.Revit.DB.ElevationMarker",
        "Autodesk.Revit.DB.ExtensibleStorage.Entity",
        "Autodesk.Revit.DB.ExtensibleStorage.Field",
        "Autodesk.Revit.DB.ExtensibleStorage.Schema",
        "Autodesk.Revit.DB.ExternalDefinition",
        "Autodesk.Revit.DB.ExternalResourceReference",
        "Autodesk.Revit.DB.ExternalResourceType",
        "Autodesk.Revit.DB.ExternalService.ExternalService",
        "Autodesk.Revit.DB.Face",
        "Autodesk.Revit.DB.FailureDefinitionAccessor",
        "Autodesk.Revit.DB.FailureMessage",
        "Autodesk.Revit.DB.Family",
        "Autodesk.Revit.DB.FamilyInstance",
        "Autodesk.Revit.DB.FamilyManager",
        "Autodesk.Revit.DB.FamilyParameter",
        "Autodesk.Revit.DB.FamilySizeTable",
        "Autodesk.Revit.DB.FamilySizeTableColumn",
        "Autodesk.Revit.DB.FamilySizeTableManager",
        "Autodesk.Revit.DB.FamilySymbol",
        "Autodesk.Revit.DB.ForgeTypeId",
        "Autodesk.Revit.DB.GeometryObject",
        "Autodesk.Revit.DB.GlobalParameter",
        "Autodesk.Revit.DB.GuidEnum",
        "Autodesk.Revit.DB.HostObject",
        "Autodesk.Revit.DB.IndependentTag",
        "Autodesk.Revit.DB.InternalOrigin",
        "Autodesk.Revit.DB.Lighting.LightFamily",
        "Autodesk.Revit.DB.LocationCurve",
        "Autodesk.Revit.DB.MEPSystem",
        "Autodesk.Revit.DB.Mechanical.Duct",
        "Autodesk.Revit.DB.Mechanical.MEPSection",
        "Autodesk.Revit.DB.Mesh",
        "Autodesk.Revit.DB.ModelPath",
        "Autodesk.Revit.DB.Panel",
        "Autodesk.Revit.DB.PaperSize",
        "Autodesk.Revit.DB.Parameter",
        "Autodesk.Revit.DB.Part",
        "Autodesk.Revit.DB.PartMaker",
        "Autodesk.Revit.DB.PerformanceAdviser",
        "Autodesk.Revit.DB.PlanViewRange",
        "Autodesk.Revit.DB.Plumbing.Pipe",
        "Autodesk.Revit.DB.PointClouds.PointCloudFilter",
        "Autodesk.Revit.DB.PrintManager",
        "Autodesk.Revit.DB.Reference",
        "Autodesk.Revit.DB.ReferencePoint",
        "Autodesk.Revit.DB.RevitLinkType",
        "Autodesk.Revit.DB.SchedulableField",
        "Autodesk.Revit.DB.ScheduleDefinition",
        "Autodesk.Revit.DB.Solid",
        "Autodesk.Revit.DB.SpatialElement",
        "Autodesk.Revit.DB.Structure.AnalyticalLinkType",
        "Autodesk.Revit.DB.Structure.Rebar",
        "Autodesk.Revit.DB.Structure.RebarShape",
        "Autodesk.Revit.DB.Structure.StructuralSettings",
        "Autodesk.Revit.DB.Subelement",
        "Autodesk.Revit.DB.SunAndShadowSettings",
        "Autodesk.Revit.DB.Surface",
        "Autodesk.Revit.DB.TableData",
        "Autodesk.Revit.DB.TableSectionData",
        "Autodesk.Revit.DB.TableView",
        "Autodesk.Revit.DB.TriangulationInterface",
        "Autodesk.Revit.DB.Units",
        "Autodesk.Revit.DB.UpdaterInfo",
        "Autodesk.Revit.DB.View",
        "Autodesk.Revit.DB.ViewSchedule",
        "Autodesk.Revit.DB.Visual.AssetProperties",
        "Autodesk.Revit.DB.Visual.AssetProperty",
        "Autodesk.Revit.DB.Wall",
        "Autodesk.Revit.DB.WallType",
        "Autodesk.Revit.DB.Workset",
        "Autodesk.Revit.DB.WorksetTable",
        "Autodesk.Revit.DB.XYZ",
        "System.Collections.IEnumerable",
        "System.IDisposable"
    ];

    /// <summary>
    ///     The types of <c>RevitAPIUI.dll</c>, the ribbon, and WPF.
    /// </summary>
    public static readonly string[] InterfaceTypes =
    [
        "Autodesk.Revit.UI.RibbonItem",
        "Autodesk.Revit.UI.RibbonPanel",
        "Autodesk.Revit.UI.UIApplication",
        "Autodesk.Windows.RibbonItem",
        "Autodesk.Windows.RibbonPanel",
        "Autodesk.Windows.RibbonTab",
        "System.ComponentModel.INotifyPropertyChanged",
        "System.Windows.DependencyObject",
        "System.Windows.Media.Color",
        "System.Windows.UIElement"
    ];

    /// <summary>
    ///     Returns the types of <c>RevitAPI.dll</c> that exist in the specified version of Revit.
    /// </summary>
    /// <param name="revitVersion">The year of the version, for example, 2027.</param>
    public static IEnumerable<string> GetRevitApiTypes(int revitVersion)
    {
        foreach (var type in RevitApiTypes)
        {
            yield return type;
        }

        if (revitVersion >= 2022)
        {
            yield return "Autodesk.Revit.DB.RevisionNumberingSequence";
        }

        if (revitVersion >= 2024)
        {
            yield return "Autodesk.Revit.DB.EvaluatedParameter";
        }
    }
}

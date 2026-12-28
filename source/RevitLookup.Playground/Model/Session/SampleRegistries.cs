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

using RevitLookup.Playground.Model.Elements;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Session;

/// <summary>
///     Creates the updaters, the schemas, and the external services that Revit and its add-ins registered.
/// </summary>
internal static class SampleRegistries
{
    private static readonly string[] UpdaterNames = ["Curtain Panel Numbering", "Door Mark Updater", "Room Tag Updater", "Rebar Constraints Updater", "Sheet Revision Updater", "Structural Connection Updater", "View Name Updater"];

    private static readonly (string Name, string Vendor, int FieldCount)[] SchemaContent =
    [
        ("AnalyticalModelSettings", "ADSK", 6),
        ("CoordinationModelData", "ADSK", 4),
        ("DataExchangeState", "ADSK", 9),
        ("ExportSettings", "ACME", 5),
        ("FabricationJobData", "ADSK", 3),
        ("IFCClassification", "ADSK", 12),
        ("IFCExportConfigurationMap", "ADSK", 1),
        ("PanelScheduleTemplate", "ACME", 7),
        ("RoomFinishes", "ACME", 8),
        ("SheetNumbering", "ACME", 2),
        ("SteelConnectionInput", "ADSK", 14),
        ("ViewRangeStorage", "ACME", 5)
    ];

    private static readonly string[] ServiceNames = ["DirectContext3DService", "ExternalResourceService", "FabricationPartService", "PipePlumbingFixtureFlowService", "DuctPressureDropService", "PipePressureDropService", "DuctFittingAndAccessoryPressureDropService", "PipeFittingAndAccessoryPressureDropService", "NavisworksExporterService", "IFCExporterService", "MultiReferenceAnnotationService", "RebarUpdateService", "TemporaryGraphicsHandlerService", "SteelConnectionsDBService", "StructuralSectionService"];

    /// <summary>
    ///     Creates the updaters.
    /// </summary>
    /// <returns>The updaters.</returns>
    public static IReadOnlyList<SampleObject> CreateUpdaters()
    {
        return UpdaterNames.Select(static name => new SampleObject("Autodesk.Revit.DB.UpdaterInfo", name)
        {
            Key = $"Updaters[\"{name}\"]",
            Description = "Office Tools",
            Values = memberName => memberName switch
            {
                "UpdaterName" => name,
                "ApplicationName" => "Office Tools",
                "AdditionalInformation" => "",
                "IsValidObject" => true,
                _ => null
            }
        }).ToArray();
    }

    /// <summary>
    ///     Creates the schemas.
    /// </summary>
    /// <param name="getDocument">The function that returns the active document.</param>
    /// <returns>The schemas.</returns>
    public static IReadOnlyList<SampleObject> CreateSchemas(Func<SampleDocument?> getDocument)
    {
        return SchemaContent.Select((schema, index) =>
        {
            var guid = StableHash.CreateGuid(schema.Name);

            return new SampleObject("Autodesk.Revit.DB.ExtensibleStorage.Schema", schema.Name)
            {
                Key = $"Schemas[\"{guid}\"]",
                Description = schema.Vendor,
                Values = memberName => memberName switch
                {
                    "SchemaName" => schema.Name,
                    "VendorId" => schema.Vendor,
                    "GUID" => guid,
                    "Documentation" => "",
                    "ReadAccessLevel" => Enumeration("Public"),
                    "WriteAccessLevel" => Enumeration(schema.Vendor == "ADSK" ? "Vendor" : "Public"),
                    "ListFields" => new SampleCollection(schema.FieldCount, () => Enumerable.Range(1, schema.FieldCount).Select(CreateField)),
                    "GetElements" => Collection(getDocument()?.Elements.Skip(index * 211).Take(index * 13 % 29).ToArray() ?? []),
                    _ => null
                }
            };
        }).ToArray();
    }

    /// <summary>
    ///     Creates the external services.
    /// </summary>
    /// <returns>The services.</returns>
    public static IReadOnlyList<SampleObject> CreateExternalServices()
    {
        return ServiceNames.Select(static (name, index) =>
        {
            var serverCount = index % 4;

            return new SampleObject("Autodesk.Revit.DB.ExternalService.ExternalService", name)
            {
                Key = $"Services[\"{name}\"]",
                Description = serverCount == 1 ? "1 server" : $"{serverCount} servers",
                Values = memberName => memberName switch
                {
                    "Name" or "Description" => name,
                    "NumberOfServers" => serverCount,
                    "VendorId" => "ADSK",
                    "IsValidObject" => true,
                    _ => null
                }
            };
        }).ToArray();
    }

    private static SampleObject CreateField(int number)
    {
        return new SampleObject("Autodesk.Revit.DB.ExtensibleStorage.Field", $"Field{number}")
        {
            Values = memberName => memberName switch
            {
                "FieldName" => $"Field{number}",
                "ContainerType" => Enumeration("Simple"),
                "ValueType" => "System.String",
                "Documentation" => "",
                _ => null
            }
        };
    }
}

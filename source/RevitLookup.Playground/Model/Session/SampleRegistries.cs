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
    private static readonly (string Name, string Information)[] UpdaterContent =
    [
        ("Curtain Panel Numbering", "Assigns consecutive marks to new curtain panels."),
        ("Door Mark Updater", "Writes the number of the room to the mark of its door."),
        ("Room Tag Updater", "Moves the tag into the room after a change of the walls."),
        ("Rebar Constraints Updater", "Updates the constraints of a rebar after a change of its host."),
        ("Sheet Revision Updater", "Writes the date of the last revision to the title block."),
        ("Structural Connection Updater", "Updates a steel connection after a change of the connected elements."),
        ("View Name Updater", "Adds the name of the level to the name of a new view.")
    ];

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

    private static readonly (string Name, string Description)[] ServiceContent =
    [
        ("DirectContext3DService", "Draws the graphics of the applications in the views."),
        ("ExternalResourceService", "Loads keynotes, links, and other files from external places."),
        ("FabricationPartService", "Calculates the pressure drop of the fabrication parts."),
        ("PipePlumbingFixtureFlowService", "Converts the fixture units of the plumbing fixtures to a flow."),
        ("DuctPressureDropService", "Calculates the pressure drop of the ducts."),
        ("PipePressureDropService", "Calculates the pressure drop of the pipes."),
        ("DuctFittingAndAccessoryPressureDropService", "Calculates the pressure drop of the duct fittings and the duct accessories."),
        ("PipeFittingAndAccessoryPressureDropService", "Calculates the pressure drop of the pipe fittings and the pipe accessories."),
        ("NavisworksExporterService", "Exports the document to Navisworks."),
        ("IFCExporterService", "Exports the document to IFC."),
        ("MultiReferenceAnnotationService", "Selects the elements that a multi-rebar annotation dimensions."),
        ("RebarUpdateService", "Calculates the shape of the free form rebars."),
        ("TemporaryGraphicsHandlerService", "Processes the clicks on the temporary graphics."),
        ("SteelConnectionsDBService", "Creates the parts of the steel connections."),
        ("StructuralSectionService", "Calculates the properties of the structural sections.")
    ];

    /// <summary>
    ///     Creates the updaters.
    /// </summary>
    /// <returns>The updaters.</returns>
    public static IReadOnlyList<SampleObject> CreateUpdaters()
    {
        return UpdaterContent.Select(static updater => new SampleObject("Autodesk.Revit.DB.UpdaterInfo", updater.Name)
        {
            Key = $"Updaters[\"{updater.Name}\"]",
            Description = "Office Tools",
            Summary = updater.Information,
            Values = memberName => memberName switch
            {
                "UpdaterName" => updater.Name,
                "ApplicationName" => "Office Tools",
                "AdditionalInformation" => updater.Information,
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
        return ServiceContent.Select(static (service, index) =>
        {
            var serverCount = index % 4;

            return new SampleObject("Autodesk.Revit.DB.ExternalService.ExternalService", service.Name)
            {
                Key = $"Services[\"{service.Name}\"]",
                Description = serverCount == 1 ? "1 server" : $"{serverCount} servers",
                Summary = service.Description,
                Values = memberName => memberName switch
                {
                    "Name" => service.Name,
                    "Description" => service.Description,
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

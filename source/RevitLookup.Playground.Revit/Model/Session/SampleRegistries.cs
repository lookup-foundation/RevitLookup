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
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Creates the updaters, the schemas, and the external services that Revit and its add-ins registered.
/// </summary>
internal static class SampleRegistries
{
    private const string NoGuid = "00000000-0000-0000-0000-000000000000";

    private static readonly (string Name, string Application, string Information)[] UpdaterContent =
    [
        ("Curtain Panel Numbering", "Facade Tools", "Assigns consecutive marks to new curtain panels."),
        ("Door Mark Updater", "Office Tools", "Writes the number of the room to the mark of its door."),
        ("Room Tag Updater", "Office Tools", "Moves the tag into the room after a change of the walls."),
        ("Rebar Constraints Updater", "Revit", "Updates the constraints of a rebar after a change of its host."),
        ("Sheet Revision Updater", "Sheet Manager", "Writes the date of the last revision to the title block."),
        ("Structural Connection Updater", "Revit", "Updates a steel connection after a change of the connected elements."),
        ("View Name Updater", "Sheet Manager", "Adds the name of the level to the name of a new view.")
    ];

    /// <summary>
    ///     The names of the fields with the types of their values.
    /// </summary>
    private static readonly (string Name, string ValueType, string Documentation)[] FieldContent =
    [
        ("Version", "System.Int32", "The version of the format."),
        ("Name", "System.String", "The name that the dialog shows."),
        ("Author", "System.String", "The person who changed the data."),
        ("ChangedAt", "System.String", "The time of the last change in the format of ISO 8601."),
        ("IsActive", "System.Boolean", ""),
        ("Status", "System.Int32", "The state of the review."),
        ("SourceId", "Autodesk.Revit.DB.ElementId", "The element from which the data comes."),
        ("ViewId", "Autodesk.Revit.DB.ElementId", ""),
        ("ExternalId", "System.Guid", "The identifier in the external system."),
        ("Origin", "Autodesk.Revit.DB.XYZ", "The insertion point."),
        ("Offset", "System.Double", "The distance from the level."),
        ("Tolerance", "System.Double", ""),
        ("Code", "System.String", "The code of the classification."),
        ("Comment", "System.String", "")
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
            Description = updater.Application,
            Summary = updater.Information,
            Values = memberName => memberName switch
            {
                "UpdaterName" => updater.Name,
                "ApplicationName" => updater.Application,
                "AdditionalInformation" => updater.Information,
                "IsOptional" => SampleRandom.Create($"Updaters/{updater.Name}").Bool(0.4f),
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
        return SchemaEntities.All.Select(schema => CreateSchema(schema, getDocument)).ToArray();
    }

    /// <summary>
    ///     Creates the external services.
    /// </summary>
    /// <returns>The services.</returns>
    public static IReadOnlyList<SampleObject> CreateExternalServices()
    {
        return ServiceContent.Select(static service =>
        {
            var random = SampleRandom.Create($"Services/{service.Name}");
            var servers = Enumerable.Range(1, random.Int(0, 3)).Select(number => StableHash.CreateGuid($"{service.Name}/{number}")).ToArray();
            var isSerializable = random.Bool(0.4f);

            return new SampleObject("Autodesk.Revit.DB.ExternalService.ExternalService", service.Name)
            {
                Key = $"Services[\"{service.Name}\"]",
                Description = servers.Length == 1 ? "1 server" : $"{servers.Length} servers",
                Summary = service.Description,
                Values = memberName => memberName switch
                {
                    "Name" => service.Name,
                    "Description" => service.Description,
                    "NumberOfServers" => servers.Length,
                    "GetRegisteredServerIds" => Collection([.. servers.Select(static server => new SampleObject("System.Guid", server))]),
                    "GetDefaultServerId" => servers.FirstOrDefault(NoGuid),
                    "ServiceId" => new SampleObject("Autodesk.Revit.DB.ExternalService.ExternalServiceId", StableHash.CreateGuid(service.Name)),
                    "GetOptions" => new SampleObject("Autodesk.Revit.DB.ExternalService.ExternalServiceOptions", "ExternalServiceOptions"),
                    "IsSerializable" => isSerializable,
                    "SupportActivation" => servers.Length > 0,
                    "VendorId" => "ADSK",
                    "IsValidObject" => true,
                    _ => null
                }
            };
        }).ToArray();
    }

    private static SampleObject CreateSchema(StorageSchema schema, Func<SampleDocument?> getDocument)
    {
        return new SampleObject("Autodesk.Revit.DB.ExtensibleStorage.Schema", schema.Name)
        {
            Key = $"Schemas[\"{schema.Guid}\"]",
            Description = schema.Vendor,
            Values = memberName => memberName switch
            {
                "SchemaName" => schema.Name,
                "VendorId" => schema.Vendor,
                "GUID" => schema.Guid,
                "Documentation" => schema.Category is null ? "" : $"The data of the {schema.Category.ToLowerInvariant()}.",
                "ReadAccessLevel" => Enumeration("Public"),
                "WriteAccessLevel" => Enumeration(schema.Vendor == "ADSK" ? "Vendor" : "Public"),
                "ReadAccessGranted" => true,
                "WriteAccessGranted" => schema.Vendor != "ADSK",
                "ApplicationGUID" => schema.Vendor == "ADSK" ? NoGuid : StableHash.CreateGuid(schema.Vendor),
                "ListFields" => new SampleCollection(schema.FieldCount, () => SampleRandom.Create($"Schemas/{schema.Name}").Shuffle(FieldContent).Take(schema.FieldCount).Select(field => CreateField(schema, field, getDocument))),
                "GetElements" => Collection(SchemaEntities.GetElements(schema, getDocument())),
                _ => null
            }
        };
    }

    private static SampleObject CreateField(StorageSchema schema, (string Name, string ValueType, string Documentation) field, Func<SampleDocument?> getDocument)
    {
        var containerType = SampleRandom.Create($"Schemas/{schema.Name}/{field.Name}").WeightedRandom(["Simple", "Array", "Map"], [0.75f, 0.15f, 0.1f]);

        return new SampleObject("Autodesk.Revit.DB.ExtensibleStorage.Field", field.Name)
        {
            Description = field.ValueType,
            Values = memberName => memberName switch
            {
                "FieldName" => field.Name,
                "ContainerType" => Enumeration(containerType),
                "ValueType" => field.ValueType,
                "KeyType" => containerType == "Map" ? "System.String" : NullObject,
                "Documentation" => field.Documentation,
                "Schema" => CreateSchema(schema, getDocument),
                // Only a field with another entity has a schema for it
                "SubSchema" => NullObject,
                "SubSchemaGUID" => NoGuid,
                "SubEntityReadAccessGranted" or "SubEntityWriteAccessGranted" => false,
                "GetSpecTypeId" => field.ValueType is "System.Double" or "Autodesk.Revit.DB.XYZ" ? ForgeTypeId("autodesk.spec.aec:length-2.0.0", "Length") : ForgeTypeId("", ""),
                _ => null
            }
        };
    }
}

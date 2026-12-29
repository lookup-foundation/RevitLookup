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

using Autodesk.Revit.DB.ExternalService;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Contains the objects that the add-ins register in Revit.
/// </summary>
internal static class SampleRegistries
{
    private static readonly SchemaField[] Fields =
    [
        new("Version", typeof(int), "The version of the format."),
        new("Name", typeof(string), "The name that the dialog shows."),
        new("Author", typeof(string), "The person who changed the data."),
        new("ChangedAt", typeof(string), "The time of the last change in the format of ISO 8601."),
        new("IsActive", typeof(bool), ""),
        new("Status", typeof(int), "The state of the review."),
        new("SourceId", typeof(ElementId), "The element from which the data comes."),
        new("ViewId", typeof(ElementId), ""),
        new("ExternalId", typeof(Guid), "The identifier in the external system."),
        new("Origin", typeof(XYZ), "The insertion point."),
        new("Offset", typeof(double), "The distance from the level."),
        new("Tolerance", typeof(double), ""),
        new("Code", typeof(string), "The code of the classification."),
        new("Comment", typeof(string), "")
    ];

    /// <summary>
    ///     Gets the updaters, which change elements after the changes of other ones.
    /// </summary>
    public static IReadOnlyList<SampleUpdater> Updaters { get; } =
    [
        new("Curtain Panel Numbering", "Facade Tools", "Assigns consecutive marks to new curtain panels."),
        new("Door Mark Updater", "Office Tools", "Writes the number of the room to the mark of its door."),
        new("Room Tag Updater", "Office Tools", "Moves the tag into the room after a change of the walls."),
        new("Rebar Constraints Updater", "Revit", "Updates the constraints of a rebar after a change of its host."),
        new("Sheet Revision Updater", "Sheet Manager", "Writes the date of the last revision to the title block."),
        new("Structural Connection Updater", "Revit", "Updates a steel connection after a change of the connected elements."),
        new("View Name Updater", "Sheet Manager", "Adds the name of the level to the name of a new view.")
    ];

    /// <summary>
    ///     Gets the external services.
    /// </summary>
    public static IReadOnlyList<SampleService> Services { get; } =
    [
        new("DirectContext3DService", "Draws the graphics of the applications in the views."),
        new("ExternalResourceService", "Loads keynotes, links, and other files from external places."),
        new("FabricationPartService", "Calculates the pressure drop of the fabrication parts."),
        new("PipePlumbingFixtureFlowService", "Converts the fixture units of the plumbing fixtures to a flow."),
        new("DuctPressureDropService", "Calculates the pressure drop of the ducts."),
        new("PipePressureDropService", "Calculates the pressure drop of the pipes."),
        new("DuctFittingAndAccessoryPressureDropService", "Calculates the pressure drop of the duct fittings and the duct accessories."),
        new("PipeFittingAndAccessoryPressureDropService", "Calculates the pressure drop of the pipe fittings and the pipe accessories."),
        new("NavisworksExporterService", "Exports the document to Navisworks."),
        new("IFCExporterService", "Exports the document to IFC."),
        new("MultiReferenceAnnotationService", "Selects the elements that a multi-rebar annotation dimensions."),
        new("RebarUpdateService", "Calculates the shape of the free form rebars."),
        new("TemporaryGraphicsHandlerService", "Processes the clicks on the temporary graphics."),
        new("SteelConnectionsDBService", "Creates the parts of the steel connections."),
        new("StructuralSectionService", "Calculates the properties of the structural sections.")
    ];

    /// <summary>
    ///     Selects the fields of a schema.
    /// </summary>
    /// <param name="schema">The schema.</param>
    /// <returns>The fields.</returns>
    public static IEnumerable<SchemaField> GetFields(StorageSchema schema)
    {
        return SampleRandom.Create($"Schemas/{schema.Name}").Shuffle(Fields).Take(schema.FieldCount);
    }
}

/// <summary>
///     Represents a field of a schema.
/// </summary>
/// <param name="Name">The name of the field.</param>
/// <param name="ValueType">The type of the value.</param>
/// <param name="Documentation">The description, which can be empty.</param>
internal sealed record SchemaField(string Name, Type ValueType, string Documentation);

/// <summary>
///     Represents an updater of an add-in.
/// </summary>
/// <param name="Name">The name of the updater.</param>
/// <param name="Application">The name of the add-in.</param>
/// <param name="Information">The description of the changes.</param>
internal sealed record SampleUpdater(string Name, string Application, string Information);

/// <summary>
///     Represents an external service with its servers.
/// </summary>
/// <param name="Name">The name of the service.</param>
/// <param name="Description">The task of the service.</param>
internal sealed record SampleService(string Name, string Description)
{
    /// <summary>
    ///     Gets the servers of the service.
    /// </summary>
    public IReadOnlyList<IExternalServer> Servers { get; } = [.. Enumerable.Range(1, SampleRandom.Create($"Services/{Name}").Int(0, 3)).Select(number => new SampleServer(Name, number))];

    /// <summary>
    ///     Gets a value indicating whether a document stores the selected server.
    /// </summary>
    public bool IsSerializable { get; } = SampleRandom.Create($"Services/{Name}/IsSerializable").Bool(0.4f);

    private sealed class SampleServer(string service, int number) : IExternalServer
    {
        public Guid GetServerId() => Guid.Parse(StableHash.CreateGuid($"{service}/{number}"));

        public string GetName() => $"{service[..^"Service".Length]}Server{number}";

        public string GetVendorId() => "ADSK";

        public string GetDescription() => $"The server {number} of the service {service}.";
    }
}

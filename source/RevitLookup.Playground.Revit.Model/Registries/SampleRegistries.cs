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

namespace RevitLookup.Playground.Revit.Model.Registries;

/// <summary>
///     Contains the objects that the add-ins register in Revit.
/// </summary>
internal static class SampleRegistries
{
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
        new("DuctPressureDropService", "Calculates the pressure drop of the ducts."),
        new("PipePressureDropService", "Calculates the pressure drop of the pipes."),
        new("NavisworksExporterService", "Exports the document to Navisworks."),
        new("IFCExporterService", "Exports the document to IFC."),
        new("RebarUpdateService", "Calculates the shape of the free form rebars."),
        new("StructuralSectionService", "Calculates the properties of the structural sections.")
    ];

    /// <summary>
    ///     Gets the schemas of Extensible Storage in the order of their names.
    /// </summary>
    public static IReadOnlyList<SampleSchema> Schemas { get; } =
    [
        new("CoordinationModelData", "ADSK", "The data of the links."),
        new("ExportSettings", "ACME", string.Empty),
        new("IFCClassification", "ADSK", "The data of the walls."),
        new("IFCExportConfigurationMap", "ADSK", string.Empty),
        new("RoomFinishes", "ACME", "The data of the rooms."),
        new("SheetNumbering", "ACME", "The data of the sheets."),
        new("SteelConnectionInput", "ADSK", "The data of the structural columns.")
    ];
}

/// <summary>
///     Represents an updater of an add-in.
/// </summary>
/// <param name="Name">The name of the updater.</param>
/// <param name="Application">The name of the add-in.</param>
/// <param name="Information">The description of the changes.</param>
internal sealed record SampleUpdater(string Name, string Application, string Information);

/// <summary>
///     Represents an external service.
/// </summary>
/// <param name="Name">The name of the service.</param>
/// <param name="Description">The task of the service.</param>
internal sealed record SampleService(string Name, string Description)
{
    /// <summary>
    ///     Gets the number of the servers of the service.
    /// </summary>
    public int ServerCount { get; } = SampleRandom.Create($"Services/{Name}").Int(0, 3);
}

/// <summary>
///     Represents a schema of Extensible Storage.
/// </summary>
/// <param name="Name">The name of the schema.</param>
/// <param name="Vendor">The identifier of the vendor.</param>
/// <param name="Documentation">The description of the stored data.</param>
internal sealed record SampleSchema(string Name, string Vendor, string Documentation);

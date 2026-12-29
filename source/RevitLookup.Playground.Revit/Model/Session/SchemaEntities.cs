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

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Defines the schemas of Extensible Storage and the elements that store their data.
/// </summary>
internal static class SchemaEntities
{
    private static readonly StorageSchema[] Schemas =
    [
        new("AnalyticalModelSettings", "ADSK", 6, "Structural Framing", 0.3f),
        new("CoordinationModelData", "ADSK", 4, "RVT Links", 1),
        new("DataExchangeState", "ADSK", 9, "Floors", 0.5f),
        new("ExportSettings", "ACME", 5, Category: null, Share: 0),
        new("FabricationJobData", "ADSK", 3, "Ducts", 0.15f),
        new("IFCClassification", "ADSK", 12, "Walls", 0.1f),
        new("IFCExportConfigurationMap", "ADSK", 1, Category: null, Share: 0),
        new("PanelScheduleTemplate", "ACME", 7, "Schedules", 0.1f),
        new("RoomFinishes", "ACME", 8, "Rooms", 0.4f),
        new("SheetNumbering", "ACME", 2, "Sheets", 0.8f),
        new("SteelConnectionInput", "ADSK", 14, "Structural Columns", 0.25f),
        new("ViewRangeStorage", "ACME", 5, "Views", 0.2f)
    ];

    /// <summary>
    ///     Gets the schemas in the order of their names.
    /// </summary>
    public static IReadOnlyList<StorageSchema> All => Schemas;

    /// <summary>
    ///     Selects the schemas whose data an element stores.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The schemas, or an empty list for most elements.</returns>
    public static IReadOnlyList<StorageSchema> GetSchemas(SampleElement element)
    {
        return element is SampleElementType ? [] : [.. Schemas.Where(schema => schema.Category == element.Category.Name && HasEntity(schema, element))];
    }

    /// <summary>
    ///     Selects the elements that store the data of a schema.
    /// </summary>
    /// <param name="schema">The schema.</param>
    /// <param name="document">The document, or <see langword="null" /> if no document is open.</param>
    /// <returns>The elements.</returns>
    public static IReadOnlyList<SampleElement> GetElements(StorageSchema schema, SampleDocument? document)
    {
        return schema.Category is null || document is null ? [] : [.. document.GetElements(schema.Category).Where(element => HasEntity(schema, element))];
    }

    private static bool HasEntity(StorageSchema schema, SampleElement element)
    {
        return element.CreateRandom(schema.Name).Bool(schema.Share);
    }
}

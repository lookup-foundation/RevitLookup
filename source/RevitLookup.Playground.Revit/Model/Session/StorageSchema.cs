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

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Represents a schema of Extensible Storage.
/// </summary>
/// <param name="Name">The name of the schema.</param>
/// <param name="Vendor">The identifier of the vendor.</param>
/// <param name="FieldCount">The number of the fields.</param>
/// <param name="Category">The category of the elements with the data, or <see langword="null" /> if no element stores it.</param>
/// <param name="Share">The share of the elements with the data.</param>
internal sealed record StorageSchema(string Name, string Vendor, int FieldCount, string? Category, float Share)
{
    /// <summary>
    ///     Gets the GUID of the schema.
    /// </summary>
    public string Guid { get; } = StableHash.CreateGuid(Name);

    /// <summary>
    ///     Gets a value indicating whether an application of Autodesk stores the data.
    /// </summary>
    public bool IsAutodesk => Vendor == "ADSK";
}

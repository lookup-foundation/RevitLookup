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

using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Session;

namespace Autodesk.Revit.DB.ExtensibleStorage;

/// <summary>The structure of the data of an add-in.</summary>
public class Schema : IDisposable
{
    internal readonly SampleSchema m_proxy;

    internal Schema(SampleSchema schema)
    {
        m_proxy = schema;
    }

    public string SchemaName => m_proxy.Name;
    public string VendorId => m_proxy.Vendor;
    public string Documentation => m_proxy.Documentation;
    public Guid GUID => Guid.Parse(StableHash.CreateGuid(m_proxy.Name));
    public static IList<Schema> ListSchemas() => [.. SampleRegistries.Schemas.Select(static schema => new Schema(schema))];
    public void Dispose() { }
}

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
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Session;
using InvalidOperationException = Autodesk.Revit.Exceptions.InvalidOperationException;

namespace Autodesk.Revit.DB.ExtensibleStorage;

/// <summary>The structure of the data of an add-in.</summary>
public class Schema : IDisposable
{
    internal readonly StorageSchema m_proxy;

    internal Schema(StorageSchema schema)
    {
        m_proxy = schema;
    }

    public string SchemaName => m_proxy.Name;
    public string VendorId => m_proxy.Vendor;
    public string Documentation => m_proxy.Category is null ? "" : $"The data of the {m_proxy.Category.ToLowerInvariant()}.";
    public Guid GUID => Guid.Parse(m_proxy.Guid);
    public Guid ApplicationGUID => m_proxy.IsAutodesk ? Guid.Empty : Guid.Parse(StableHash.CreateGuid(m_proxy.Vendor));
    public AccessLevel ReadAccessLevel => AccessLevel.Public;
    public AccessLevel WriteAccessLevel => m_proxy.IsAutodesk ? AccessLevel.Vendor : AccessLevel.Public;
    public static IList<Schema> ListSchemas() => [.. SchemaEntities.All.Select(static schema => new Schema(schema))];
    public static Schema? Lookup(Guid guid) => ListSchemas().FirstOrDefault(schema => schema.GUID == guid);
    public bool ReadAccessGranted() => true;
    public bool WriteAccessGranted() => !m_proxy.IsAutodesk;
    public Field? GetField(string name) => ListFields().FirstOrDefault(field => field.FieldName == name);
    public IList<Field> ListFields() => [.. SampleRegistries.GetFields(m_proxy).Select(field => new Field(m_proxy, field))];
    public void Dispose() { }
}

/// <summary>A field of a schema.</summary>
public class Field : IDisposable
{
    internal readonly (StorageSchema Schema, SchemaField Field) m_proxy;

    internal Field(StorageSchema schema, SchemaField field)
    {
        m_proxy = (schema, field);
    }

    public string FieldName => m_proxy.Field.Name;
    public string Documentation => m_proxy.Field.Documentation;
    public ContainerType ContainerType => SampleRandom.Create($"Schemas/{m_proxy.Schema.Name}/{FieldName}").WeightedRandom([ContainerType.Simple, ContainerType.Array, ContainerType.Map], [0.75f, 0.15f, 0.1f]);
    public Type ValueType => m_proxy.Field.ValueType;
    public Type? KeyType => ContainerType is ContainerType.Map ? typeof(string) : null;
    public Schema Schema => new(m_proxy.Schema);
    public Schema? SubSchema => null;
    public ForgeTypeId GetSpecTypeId() => ValueType == typeof(double) || ValueType == typeof(XYZ) ? SpecTypeId.Length : new ForgeTypeId("");
    public void Dispose() { }
}

/// <summary>The data of an add-in in an element.</summary>
public class Entity : IDisposable
{
    internal readonly Schema? m_proxy;

    internal Entity(Schema? schema)
    {
        m_proxy = schema;
    }

    public Schema? Schema => m_proxy;
    public Guid SchemaGUID => m_proxy?.GUID ?? Guid.Empty;
    public bool IsValid() => m_proxy is not null;
    public T Get<T>(string fieldName) => throw new InvalidOperationException($"The field \"{fieldName}\" has another type.");
    public void Dispose() { }
}

/// <summary>Selects the elements with the data of an add-in.</summary>
public sealed class ExtensibleStorageFilter : ElementFilter
{
    internal readonly Guid m_proxy;

    public ExtensibleStorageFilter(Guid guid)
    {
        m_proxy = guid;
    }

    internal override bool Passes(SampleElement element) => element.Object.GetEntitySchemaGuids().Contains(m_proxy);
}

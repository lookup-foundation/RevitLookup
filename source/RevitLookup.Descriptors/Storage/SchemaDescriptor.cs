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

using Autodesk.Revit.DB.ExtensibleStorage;

namespace RevitLookup.Descriptors.Storage;

internal sealed class SchemaDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorConfigurator<Document>, IDescriptorAnnotator
{
    private readonly Schema _schema;

    public SchemaDescriptor(Schema schema)
    {
        _schema = schema;
        Name = schema.SchemaName;
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> Aliases => [_schema.GUID.ToString()];

    /// <inheritdoc />
    /// <value>The ID of the vendor.</value>
    public string RowText => _schema.VendorId;

    /// <inheritdoc />
    public string Summary => _schema.Documentation;

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Schema.Dispose)).Disable();
        configuration.Member(nameof(Schema.ListFields)).Resolve(ResolveListFields);
        return;

        IVariant ResolveListFields()
        {
            using var accessScope = SchemaAccessScope.Open();
            return Variants.Value(_schema.ListFields());
        }
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator<Document> configuration)
    {
        configuration.Extension("GetElements").Register(context => new FilteredElementCollector(context).WherePasses(new ExtensibleStorageFilter(_schema.GUID)).ToElements());
    }
}

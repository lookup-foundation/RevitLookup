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
using LookupEngine.Abstractions.Enums;

namespace RevitLookup.Descriptors.Tests.Storage;

internal sealed class EntityDescriptorTests : DocumentTest
{
    private const string FieldName = "Comment";
    private const string FieldValue = "Private value";

    [Test]
    [Arguments(AccessLevel.Public)]
    [Arguments(AccessLevel.Vendor)]
    public async Task Decompose_Entity_ReturnsValueOfField(AccessLevel readAccessLevel)
    {
        // Arrange
        var schema = CreateSchema(readAccessLevel);
        var wall = StoreEntity(schema);

        // Act
        var entity = Decompose(wall).GetMember(nameof(Element.GetEntity)).Value;
        var fieldValues = Decompose(entity.RawValue!).GetMembers(nameof(Entity.Get)).Select(static member => member.Value.RawValue);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(entity.Description).IsEqualTo(schema.SchemaName);
            await Assert.That(fieldValues).Contains(FieldValue);
        }
    }

    [Test]
    public async Task Decompose_PrivateSchema_RestoresAccessCheck()
    {
        // Arrange
        var schema = CreateSchema(AccessLevel.Vendor);

        // Act
        var listFields = Decompose(schema).GetMember(nameof(Schema.ListFields));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(listFields.State).IsEqualTo(MemberState.Evaluated);
            await Assert.That(schema.ReadAccessGranted()).IsFalse().Because("other add-ins in the process obey the access level");
        }
    }

    [Test]
    public async Task GetDescriptor_Schema_HasGuidAndVendor()
    {
        // Arrange
        var schema = CreateSchema(AccessLevel.Public);

        // Act
        var descriptor = RevitDescriptors.Default.GetDescriptor(schema)!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(descriptor.Aliases).IsEquivalentTo([schema.GUID.ToString()]);
            await Assert.That(((IDescriptorAnnotator)descriptor).RowText).IsEqualTo(schema.VendorId);
        }
    }

    private static Schema CreateSchema(AccessLevel readAccessLevel)
    {
        var builder = new SchemaBuilder(Guid.NewGuid());
        builder.SetSchemaName($"Schema_{Guid.NewGuid():N}");
        builder.SetVendorId("OtherVendor");
        builder.SetReadAccessLevel(readAccessLevel);
        builder.SetWriteAccessLevel(AccessLevel.Public);
        builder.AddSimpleField(FieldName, typeof(string));

        return builder.Finish();
    }

    private Wall StoreEntity(Schema schema)
    {
        var wall = CreateWall();
        return Change(() =>
        {
            var entity = new Entity(schema);
            entity.Set(FieldName, FieldValue);
            wall.SetEntity(entity);

            return wall;
        });
    }
}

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

using RevitLookup.Backend.Inspection.Identifiers;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Identifiers;

internal sealed class IdentifierCatalogTests
{
    private readonly IdentifierCatalog _catalog = new(typeof(Autodesk.Revit.DB.ForgeTypeId).Assembly);

    [Test]
    public async Task Classes_Assembly_ContainEnumerationsBeforeTypeIds()
    {
        // Act
        var classes = _catalog.Classes;

        // Assert
        await Assert.That(classes.Select(static item => item.Name)).IsEquivalentTo(["BuiltInParameter", "BuiltInCategory", "SpecTypeId", "UnitTypeId"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Classes_TwoNamesOfOneValue_ContainBoth()
    {
        // Act
        var parameters = _catalog.Classes.Single(static item => item.Name == "BuiltInParameter").Identifiers;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(parameters.Select(static item => item.Name)).IsEquivalentTo(["ALL_MODEL_MARK", "DOOR_NUMBER", "CURVE_ELEM_LENGTH"], CollectionOrdering.Matching);
            await Assert.That(parameters.Select(static item => item.Value!)).IsEquivalentTo(["-1001203", "-1001203", "-1004005"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Classes_TypeIds_ContainOnlyStaticPropertiesOfNestedClasses()
    {
        // Act
        var specs = _catalog.Classes.Single(static item => item.Name == "SpecTypeId").Identifiers;

        // Assert
        await Assert.That(specs.Select(static item => item.Name)).IsEquivalentTo(["Length", "Boolean.YesNo"]);
    }

    [Test]
    [Arguments("BuiltInParameter.ALL_MODEL_MARK", "ALL_MODEL_MARK")]
    [Arguments("SpecTypeId.Boolean.YesNo", "YesNo")]
    [Arguments("SpecTypeId.Boolean", null)]
    [Arguments("BuiltInParameter", null)]
    [Arguments("Document", null)]
    public async Task Find_Path_ReturnsDeclaration(string path, string? expectedName)
    {
        // Act
        var member = _catalog.Find(path);

        // Assert
        await Assert.That(member?.Name).IsEqualTo(expectedName);
    }
}

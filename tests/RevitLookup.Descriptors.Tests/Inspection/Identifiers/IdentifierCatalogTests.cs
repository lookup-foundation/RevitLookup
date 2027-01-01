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

using Nice3point.TUnit.Revit;
using RevitLookup.Backend.Inspection.Identifiers;

namespace RevitLookup.Descriptors.Tests.Inspection.Identifiers;

internal sealed class IdentifierCatalogTests : RevitApiTest
{
    [Test]
    public async Task Classes_RevitApi_ContainEveryIdentifier()
    {
        // Arrange
        var revitApi = typeof(Document).Assembly;

        // Act
        var classes = new IdentifierCatalog(revitApi).Classes.ToDictionary(static item => item.Name, static item => item.Identifiers.Select(static identifier => identifier.Name));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(classes["BuiltInParameter"]).IsEquivalentTo(Enum.GetNames(typeof(BuiltInParameter)));
            await Assert.That(classes["BuiltInCategory"]).IsEquivalentTo(Enum.GetNames(typeof(BuiltInCategory)));
            await Assert.That(classes["SpecTypeId"]).Contains("Length");
            await Assert.That(classes["UnitTypeId"]).Contains("Millimeters");
            await Assert.That(classes.Keys.Where(name => revitApi.GetType($"Autodesk.Revit.DB.{name}") is null)).IsEmpty().Because("the window opens the page of the class in this namespace");
        }
    }
}

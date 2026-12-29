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

using System.Globalization;
using System.Reflection;
using RevitLookup.Architecture.Tests.Descriptors;
using RevitLookup.Backend.Inspection.Identifiers;
using TUnit.Assertions.Enums;
using AssemblyMetadata = RevitLookup.Architecture.Tests.Descriptors.AssemblyMetadata;

namespace RevitLookup.Architecture.Tests.Identifiers;

internal sealed class IdentifierCatalogTests
{
    [Test]
    [MethodDataSource<CompiledProject>(nameof(CompiledProject.FindRevitVersions))]
    public async Task Classes_RevitVersion_ContainEveryIdentifier(int revitVersion)
    {
        // Arrange
        var path = FindRevitApi(revitVersion);
        using var metadata = new AssemblyMetadata(path);
        var expectedParameters = metadata.ReadEnumeration("Autodesk.Revit.DB.BuiltInParameter");
        var expectedCategories = metadata.ReadEnumeration("Autodesk.Revit.DB.BuiltInCategory");
        var expectedTypeIds = metadata.ReadStaticProperties("Autodesk.Revit.DB.ForgeTypeId");

        // Act
        using var context = CreateContext(revitVersion);
        var classes = new IdentifierCatalog(context.LoadFromAssemblyPath(path)).Classes;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(classes.Take(2).Select(static item => item.Name)).IsEquivalentTo(["BuiltInParameter", "BuiltInCategory"], CollectionOrdering.Matching);
            await Assert.That(classes[0].Identifiers.ToDictionary(static item => item.Name, static item => long.Parse(item.Value!, CultureInfo.InvariantCulture))).IsEquivalentTo(expectedParameters);
            await Assert.That(classes[1].Identifiers.ToDictionary(static item => item.Name, static item => long.Parse(item.Value!, CultureInfo.InvariantCulture))).IsEquivalentTo(expectedCategories);
            await Assert.That(classes.Skip(2).SelectMany(static item => item.Identifiers.Select(identifier => $"{item.Name}.{identifier.Name}"))).IsEquivalentTo(expectedTypeIds);
            await Assert.That(classes.Skip(2).Select(static item => item.Name)).IsInOrder();
        }
    }

    [Test]
    [MethodDataSource<CompiledProject>(nameof(CompiledProject.FindRevitVersions))]
    public async Task Classes_RevitVersion_HaveNamespaceOfDocumentation(int revitVersion)
    {
        // Arrange
        using var context = CreateContext(revitVersion);
        var assembly = context.LoadFromAssemblyPath(FindRevitApi(revitVersion));

        // Act
        var classes = new IdentifierCatalog(assembly).Classes;

        // Assert
        await Assert.That(classes.Where(item => assembly.GetType($"Autodesk.Revit.DB.{item.Name}") is null)).IsEmpty().Because("the window opens the page of the class in this namespace");
    }

    [Test]
    public async Task Classes_Revit2027_HaveKnownCounts()
    {
        // Arrange
        using var context = CreateContext(2027);

        // Act
        var classes = new IdentifierCatalog(context.LoadFromAssemblyPath(FindRevitApi(2027))).Classes;

        // Assert
        await Assert.That(classes.Select(static item => (item.Name, item.Identifiers.Count))).IsEquivalentTo(
        [
            ("BuiltInParameter", 3846),
            ("BuiltInCategory", 1222),
            ("DisciplineTypeId", 8),
            ("GroupTypeId", 128),
            ("ParameterTypeId", 3805),
            ("SpecTypeId", 167),
            ("SymbolTypeId", 401),
            ("UnitTypeId", 333)
        ], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Classes_TwoNamesOfOneValue_ContainBoth()
    {
        // Arrange
        using var context = CreateContext(2027);

        // Act
        var parameters = new IdentifierCatalog(context.LoadFromAssemblyPath(FindRevitApi(2027))).Classes[0].Identifiers;

        // Assert
        await Assert.That(parameters.Where(static item => item.Value == "-1001203").Select(static item => item.Name)).IsEquivalentTo(["ALL_MODEL_MARK", "DOOR_NUMBER"]);
    }

    [Test]
    [Arguments("BuiltInParameter.ALL_MODEL_MARK", "ALL_MODEL_MARK")]
    [Arguments("SpecTypeId.Boolean.YesNo", "YesNo")]
    [Arguments("SpecTypeId.Boolean", null)]
    [Arguments("BuiltInParameter", null)]
    [Arguments("Document", null)]
    public async Task Find_Path_ReturnsDeclaration(string path, string? expectedName)
    {
        // Arrange
        using var context = CreateContext(2027);
        var catalog = new IdentifierCatalog(context.LoadFromAssemblyPath(FindRevitApi(2027)));

        // Act
        var member = catalog.Find(path);

        // Assert
        await Assert.That(member?.Name).IsEqualTo(expectedName);
    }

    private static MetadataLoadContext CreateContext(int revitVersion)
    {
        return new MetadataLoadContext(new PathAssemblyResolver(CompiledProject.Read("RevitLookup.Descriptors", revitVersion).ReferencePaths));
    }

    private static string FindRevitApi(int revitVersion)
    {
        return CompiledProject.Read("RevitLookup.Descriptors", revitVersion).ReferencePaths.Single(static path => Path.GetFileName(path) == "RevitAPI.dll");
    }
}

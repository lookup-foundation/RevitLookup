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

using System.Reflection;
using System.Runtime.InteropServices;
using RevitLookup.Backend.Inspection.Identifiers;

namespace RevitLookup.Backend.Tests.Inspection.Identifiers;

internal sealed class IdentifierCatalogTests
{
    [Test]
    [MethodDataSource(nameof(GetApiVersions))]
    public async Task Classes_EachRevitVersion_ContainIdentifiersOfRevitApi(string apiVersion)
    {
        // Arrange
        using var context = CreateContext(apiVersion);
        var revitApi = context.LoadFromAssemblyName("RevitAPI");

        // Act
        var classes = new IdentifierCatalog(revitApi).Classes.ToDictionary(static item => item.Name, static item => item.Identifiers.Select(static identifier => identifier.Name));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(classes["BuiltInParameter"]).IsEquivalentTo(revitApi.GetType("Autodesk.Revit.DB.BuiltInParameter")!.GetEnumNames());
            await Assert.That(classes["BuiltInCategory"]).IsEquivalentTo(revitApi.GetType("Autodesk.Revit.DB.BuiltInCategory")!.GetEnumNames());
            await Assert.That(classes["SpecTypeId"]).Contains("Length");
            await Assert.That(classes["UnitTypeId"]).Contains("Millimeters");
            await Assert.That(classes.Keys.Where(name => revitApi.GetType($"Autodesk.Revit.DB.{name}") is null)).IsEmpty().Because("the window opens the page of the class in this namespace");
        }
    }

    [Test]
    public async Task Classes_TwoNamesOfOneValue_ContainBoth()
    {
        // Arrange
        using var context = CreateContext(GetApiVersions()[^1]);

        // Act
        var parameters = new IdentifierCatalog(context.LoadFromAssemblyName("RevitAPI")).Classes[0].Identifiers;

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
        using var context = CreateContext(GetApiVersions()[^1]);
        var catalog = new IdentifierCatalog(context.LoadFromAssemblyName("RevitAPI"));

        // Act
        var member = catalog.Find(path);

        // Assert
        await Assert.That(member?.Name).IsEqualTo(expectedName);
    }

    public static string[] GetApiVersions()
    {
        return ReadMetadata("RevitApi").Split(';');
    }

    private static MetadataLoadContext CreateContext(string apiVersion)
    {
        var revitApi = Directory.EnumerateFiles(Path.Combine(ReadMetadata("NuGetPackageRoot"), "nice3point.revit.api.revitapi", apiVersion), "RevitAPI.dll", SearchOption.AllDirectories);
        var platform = Directory.EnumerateFiles(RuntimeEnvironment.GetRuntimeDirectory(), "*.dll");

        return new MetadataLoadContext(new PathAssemblyResolver([..revitApi, ..platform]));
    }

    private static string ReadMetadata(string key)
    {
        return typeof(IdentifierCatalogTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().Single(metadata => metadata.Key == key).Value!;
    }
}

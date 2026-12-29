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

namespace RevitLookup.Architecture.Tests.Descriptors;

internal sealed class DescriptorMapTests
{
    /// <summary>
    ///     The assemblies that Revit loads only with its interface.
    /// </summary>
    private static readonly string[] InterfaceAssemblies = ["AdWindows", "PresentationCore", "PresentationFramework", "RevitAPIUI", "RevitAPIUIMacros", "UIFramework", "UIFrameworkServices", "WindowsBase"];

    [Test]
    [MethodDataSource<CompiledProject>(nameof(CompiledProject.FindRevitVersions))]
    public async Task RevitDescriptors_ReleasedTypes_AreDescribed(int revitVersion)
    {
        // Arrange
        using var metadata = new AssemblyMetadata(CompiledProject.Read("RevitLookup.Descriptors", revitVersion).AssemblyPath);

        // Act
        var describedTypes = metadata.ReadDescribedTypes();

        // Assert
        await Assert.That(ReleasedTypes.GetRevitApiTypes(revitVersion).Except(describedTypes)).IsEmpty();
    }

    [Test]
    [MethodDataSource<CompiledProject>(nameof(CompiledProject.FindRevitVersions))]
    public async Task RevitUiDescriptors_ReleasedTypes_AreDescribed(int revitVersion)
    {
        // Arrange
        using var metadata = new AssemblyMetadata(CompiledProject.Read("RevitLookup", revitVersion).AssemblyPath);

        // Act
        var describedTypes = metadata.ReadDescribedTypes();

        // Assert
        await Assert.That(ReleasedTypes.InterfaceTypes.Except(describedTypes)).IsEmpty();
    }

    [Test]
    [MethodDataSource<CompiledProject>(nameof(CompiledProject.FindRevitVersions))]
    public async Task RevitDescriptors_CompiledLibrary_UsesNoInterfaceAssembly(int revitVersion)
    {
        // Arrange
        using var metadata = new AssemblyMetadata(CompiledProject.Read("RevitLookup.Descriptors", revitVersion).AssemblyPath);

        // Act
        var references = metadata.ReadReferences();

        // Assert
        await Assert.That(references.Intersect(InterfaceAssemblies)).IsEmpty().Because("the library works in Revit without its interface");
    }

    [Test]
    [MethodDataSource<CompiledProject>(nameof(CompiledProject.FindRevitVersions))]
    public async Task PublicApi_CompiledLibrary_ContainsOnlyMapAndQuantity(int revitVersion)
    {
        // Arrange
        using var metadata = new AssemblyMetadata(CompiledProject.Read("RevitLookup.Descriptors", revitVersion).AssemblyPath);

        // Act
        var publicApi = metadata.ReadPublicApi();

        // Assert
        await Assert.That(publicApi).IsEquivalentTo(["RevitLookup.Descriptors.IDescriptorMeasurer", "RevitLookup.Descriptors.IDescriptorMeasurer.get_Quantity", "RevitLookup.Descriptors.RevitDescriptors", "RevitLookup.Descriptors.RevitDescriptors.get_Default"]).Because("each public member of the package remains compatible in the next releases");
    }

    [Test]
    [Arguments("Autodesk.Revit.DB.Wall", "Autodesk.Revit.DB.Wall")]
    [Arguments("Autodesk.Revit.DB.Floor", "Autodesk.Revit.DB.HostObject")]
    [Arguments("Autodesk.Revit.DB.Level", "Autodesk.Revit.DB.DatumPlane")]
    [Arguments("Autodesk.Revit.DB.Phase", "Autodesk.Revit.DB.Element")]
    [Arguments("Autodesk.Revit.DB.FloorType", "Autodesk.Revit.DB.HostObjAttributes")]
    [Arguments("Autodesk.Revit.DB.GridType", "Autodesk.Revit.DB.ElementType")]
    [Arguments("Autodesk.Revit.DB.AnnotationSymbolType", "Autodesk.Revit.DB.FamilySymbol")]
    [Arguments("Autodesk.Revit.DB.ViewSchedule", "Autodesk.Revit.DB.ViewSchedule")]
    [Arguments("Autodesk.Revit.DB.Electrical.PanelScheduleView", "Autodesk.Revit.DB.TableView")]
    [Arguments("Autodesk.Revit.DB.ViewPlan", "Autodesk.Revit.DB.View")]
    [Arguments("Autodesk.Revit.DB.Line", "Autodesk.Revit.DB.Curve")]
    [Arguments("Autodesk.Revit.DB.PlanarFace", "Autodesk.Revit.DB.Face")]
    [Arguments("Autodesk.Revit.DB.Point", "Autodesk.Revit.DB.GeometryObject")]
    [Arguments("Autodesk.Revit.DB.InternalDefinition", "Autodesk.Revit.DB.Definition")]
    [Arguments("Autodesk.Revit.DB.Architecture.Room", "Autodesk.Revit.DB.SpatialElement")]
    public async Task RevitDescriptors_DerivedType_HasNearestDescribedType(string type, string expectedType)
    {
        foreach (var revitVersion in CompiledProject.FindRevitVersions())
        {
            // Arrange
            var project = CompiledProject.Read("RevitLookup.Descriptors", revitVersion);
            using var library = new AssemblyMetadata(project.AssemblyPath);
            using var revitApi = new AssemblyMetadata(project.ReferencePaths.Single(static path => Path.GetFileName(path) == "RevitAPI.dll"));

            var describedTypes = library.ReadDescribedTypes();
            var baseTypes = revitApi.ReadBaseTypes();

            // Act
            var nearestType = type;
            while (!describedTypes.Contains(nearestType))
            {
                nearestType = baseTypes[nearestType];
            }

            // Assert
            await Assert.That(nearestType).IsEqualTo(expectedType).Because($"LookupEngine selects the nearest described base type in Revit {revitVersion}");
        }
    }
}

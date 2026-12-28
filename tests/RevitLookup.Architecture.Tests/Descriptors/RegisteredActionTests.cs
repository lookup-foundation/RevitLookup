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

internal sealed class RegisteredActionTests
{
    [Test]
    [MethodDataSource<CompiledProject>(nameof(CompiledProject.FindRevitVersions))]
    public async Task AddinActions_ReleasedCommands_AreRegistered(int revitVersion)
    {
        // Arrange
        using var library = new AssemblyMetadata(CompiledProject.Read("RevitLookup.Descriptors", revitVersion).AssemblyPath);
        using var addin = new AssemblyMetadata(CompiledProject.Read("RevitLookup", revitVersion).AssemblyPath);

        // Act
        RegisteredAction[] actions = [.. addin.ReadActions(), .. library.ReadActions()];

        // Assert
        await Assert.That(ReleasedActions.GetActions(revitVersion).Except(actions)).IsEmpty();
    }

    [Test]
    [MethodDataSource<CompiledProject>(nameof(CompiledProject.FindRevitVersions))]
    public async Task RevitActions_CompiledLibrary_ContainsCommandsWithoutInterface(int revitVersion)
    {
        // Arrange
        using var library = new AssemblyMetadata(CompiledProject.Read("RevitLookup.Descriptors", revitVersion).AssemblyPath);

        // Act
        var actions = library.ReadActions();

        // Assert
        await Assert.That(actions).IsEquivalentTo(
        [
            new RegisteredAction(Type: "Autodesk.Revit.DB.Element", ActionId: "delete"),
            new RegisteredAction(Type: "Autodesk.Revit.DB.PerformanceAdviser", ActionId: "checkModel"),
            new RegisteredAction(Type: "Autodesk.Revit.DB.PerformanceAdviserRuleId", ActionId: "checkModel")
        ]);
    }

    [Test]
    [MethodDataSource<CompiledProject>(nameof(CompiledProject.FindRevitVersions))]
    public async Task RevitDescriptors_VisualizedTypes_HavePicture(int revitVersion)
    {
        // Arrange
        using var library = new AssemblyMetadata(CompiledProject.Read("RevitLookup.Descriptors", revitVersion).AssemblyPath);

        // Act
        var descriptors = library.ReadImplementations("IDescriptorPreviewer");

        // Assert
        await Assert.That(ReleasedActions.VisualizedDescriptors.Except(descriptors)).IsEmpty();
    }
}

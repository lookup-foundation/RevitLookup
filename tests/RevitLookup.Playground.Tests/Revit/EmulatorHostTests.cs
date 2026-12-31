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

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RevitLookup.Playground.Revit;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Playground.Tests.Revit;

[NotInParallel(ProductFolderOptions.NameVariable)]
internal sealed class EmulatorHostTests
{
    [Test]
    [Arguments(null, "RevitLookup.Playground")]
    [Arguments("RevitLookup.Custom", "RevitLookup.Custom")]
    public async Task CreateBuilder_EnvironmentVariable_SelectsFolderOfEmulatorAndCommandLine(string? variable, string expectedName)
    {
        // Arrange
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, variable);

        // Act
        var emulatorName = GetProductFolderName();
        var commandLineName = ProductFolderOptions.FromEnvironment(BuildEnvironment.Name).Name;
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, null);

        // Assert
        await Assert.That(emulatorName).IsEqualTo(expectedName);
        await Assert.That(commandLineName).IsEqualTo(expectedName).Because("the pipe of the background process contains the name of the folder");
    }

    private static string GetProductFolderName()
    {
        using var services = EmulatorHost.CreateBuilder([]).Services.BuildServiceProvider();

        return services.GetRequiredService<IOptions<ProductFolderOptions>>().Value.Name;
    }
}

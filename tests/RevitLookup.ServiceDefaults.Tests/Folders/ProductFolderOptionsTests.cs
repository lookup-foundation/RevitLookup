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

using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.ServiceDefaults.Tests.Folders;

[NotInParallel(ProductFolderOptions.NameVariable)]
internal sealed class ProductFolderOptionsTests
{
    [Test]
    [Arguments("Production", "RevitLookup")]
    [Arguments("Development", "RevitLookup.Playground")]
    public async Task FromEnvironment_WithoutVariable_IsFolderOfEnvironment(string environmentName, string expectedName)
    {
        // Act
        var options = ProductFolderOptions.FromEnvironment(environmentName);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(options.RoamingDataPath).IsEqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LookupFoundation", expectedName));
            await Assert.That(options.LocalDataPath).IsEqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LookupFoundation", expectedName));
        }
    }

    [Test]
    [Arguments("Production", "RevitLookup")]
    [Arguments("Development", "RevitLookup.Custom")]
    public async Task FromEnvironment_Variable_IsUsedOnlyOutsideProduction(string environmentName, string expectedName)
    {
        // Arrange
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, "RevitLookup.Custom");

        // Act
        var options = ProductFolderOptions.FromEnvironment(environmentName);
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, null);

        // Assert
        await Assert.That(options.Name).IsEqualTo(expectedName);
        await Assert.That(ProductFolderOptions.NameVariable).IsEqualTo("ProductFolder__Name");
    }
}

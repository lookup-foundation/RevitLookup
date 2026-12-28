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

using Microsoft.Extensions.Configuration;
using RevitLookup.Contracts.Folders;

namespace RevitLookup.Contracts.Tests.Folders;

internal sealed class ProductFolderOptionsTests
{
    [Test]
    public async Task FromConfiguration_WithoutName_IsFolderOfInstalledProduct()
    {
        // Act
        var options = ProductFolderOptions.FromConfiguration(new ConfigurationBuilder().Build());

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(options.RoamingDataPath).IsEqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LookupFoundation", "RevitLookup"));
            await Assert.That(options.LocalDataPath).IsEqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LookupFoundation", "RevitLookup"));
        }
    }

    [Test]
    public async Task FromConfiguration_ConfiguredName_ReplacesDefault()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection([new KeyValuePair<string, string?>("ProductFolder:Name", "RevitLookup.Custom")])
            .Build();

        // Act
        var options = ProductFolderOptions.FromConfiguration(configuration);

        // Assert
        await Assert.That(options.Name).IsEqualTo("RevitLookup.Custom");
        await Assert.That(ProductFolderOptions.NameVariable).IsEqualTo("ProductFolder__Name");
    }
}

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

using Build.Pipeline;
using Build.Pipeline.Versioning;
using TUnit.Assertions.Enums;

namespace Build.Tests.Versioning;

internal sealed class AddinVersionTests
{
    [Test]
    public async Task CreateAll_ConfigurationsWithVersions_ReturnsVersionOfEachRevit()
    {
        // Arrange
        var versions = new Dictionary<string, string>
        {
            ["Release.R27"] = "2027.0.4",
            ["Release.R26"] = "2026.1.4"
        };

        // Act
        var addins = AddinVersion.CreateAll(["Release.R26", "Release.R27"], versions);

        // Assert
        await Assert.That(addins).IsEquivalentTo(
        [
            new AddinVersion { Configuration = "Release.R26", RevitVersion = 2026, Version = "2026.1.4" },
            new AddinVersion { Configuration = "Release.R27", RevitVersion = 2027, Version = "2027.0.4" }
        ], CollectionOrdering.Matching);
    }

    [Test]
    public async Task CreateAll_DifferentConfigurationsAndVersions_NamesEachDifference()
    {
        // Arrange
        var versions = new Dictionary<string, string>
        {
            ["Release.R26"] = "2026.1.4"
        };

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() => AddinVersion.CreateAll(["Release.R27"], versions));

        // Assert
        await Assert.That(exception.Message).Contains("'Release.R26' has no configuration").And.Contains("'Release.R27' without a version");
    }

    [Test]
    [Arguments("Release.R27", "2027.0.4", true)]
    [Arguments("Release.R27", "2027.1.0-preview.1", true)]
    [Arguments("Release.R27", "2026.1.4", false)]
    [Arguments("Release.R27", "2027.0", false)]
    [Arguments("Release", "2027.0.4", false)]
    [Arguments("Release.R2027", "2027.0.4", false)]
    public async Task Validate_VersionOfConfiguration_RequiresMajorNumberOfRevit(string configuration, string version, bool isValid)
    {
        // Arrange
        var options = new BuildOptions
        {
            Versions = new Dictionary<string, string>
            {
                [configuration] = version
            }
        };

        // Act
        var result = new BuildVersionsValidator().Validate(null, options);

        // Assert
        await Assert.That(result.Succeeded).IsEqualTo(isValid);
    }
}

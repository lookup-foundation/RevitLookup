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
using Build.Pipeline.Publishing;
using Build.Pipeline.Versioning;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ModularPipelines;

namespace Build.Tests.Versioning;

internal sealed class ResolveVersioningTests
{
    [Test]
    [Arguments("2027.0.4", "2027.0.4", false)]
    [Arguments("2027.1.0-preview.1", "2027.1.0-preview.1", true)]
    [Arguments("", "2027.1.0-preview.5", true)]
    public async Task ResolveVersioning_VersionOfTag_ReplacesCalculatedVersion(string tag, string expectedVersion, bool isPrerelease, CancellationToken cancellationToken)
    {
        // Arrange
        var recorder = new CommandRecorder(command => command switch
        {
            _ when command.StartsWith("dotnet tool install ", StringComparison.Ordinal) => CommandResult.Ok(),
            _ when command.Contains("dotnet-gitversion", StringComparison.Ordinal) => CommandResult.Ok("2027.1.0-preview.5\n"),
            _ => null
        });

        var builder = TestPipeline.CreateBuilder(recorder, new Dictionary<string, string?>
        {
            ["Publish:Version"] = tag
        });

        builder.Services.AddOptions<BuildOptions>().Bind(builder.Configuration.GetSection(BuildOptions.ConfigurationSectionName));
        builder.Services.AddOptions<PublishOptions>().Bind(builder.Configuration.GetSection(PublishOptions.ConfigurationSectionName));
        builder.AddModule<ResolveVersioningModule>();

        // Act
        var summary = await builder.RunAsync(cancellationToken);

        // Assert
        var versioning = summary.GetResult<ResolveVersioningModule, ResolveVersioningResult>().Value;

        await Assert.That(versioning.Version).IsEqualTo(expectedVersion);
        await Assert.That(versioning.IsPrerelease).IsEqualTo(isPrerelease);
        await Assert.That(versioning.Addins.Select(addin => addin.RevitVersion)).IsEquivalentTo([2021, 2022, 2023, 2024, 2025, 2026, 2027]);
    }
    [Test]
    [Arguments("2027.0.4", "2026.1.4", "2026.1.4")]
    [Arguments("2027.0.4-preview.1", "2026.1.4", "2026.1.4-preview.1")]
    [Arguments("2027.0.5-529-publish-package.3", "2026.1.4", "2026.1.4-529-publish-package.3")]
    [Arguments("2027.1.0-preview.2", "2026.2.0-preview.1", "2026.2.0-preview.1")]
    [Arguments("2027.0.4", "2026.2.0-preview.1", "2026.2.0-preview.1")]
    public async Task GetPackageVersion_VersionOfRelease_AddsItsLabel(string releaseVersion, string addinVersion, string expectedVersion)
    {
        // Arrange
        var addin = new AddinVersion { Configuration = "Release.R26", RevitVersion = 2026, Version = addinVersion };
        var versioning = new ResolveVersioningResult { Version = releaseVersion, PreviousVersion = null, Addins = [addin] };

        // Act
        var packageVersion = versioning.GetPackageVersion(addin);

        // Assert
        await Assert.That(packageVersion).IsEqualTo(expectedVersion);
    }
}

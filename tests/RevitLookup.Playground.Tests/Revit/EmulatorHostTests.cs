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
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RevitLookup.Playground.GitHub.Settings;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Updates;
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

    [Test]
    public async Task Start_NoAddressOfGitHub_StartsServerAndRevit(CancellationToken cancellationToken)
    {
        // Arrange
        var builder = EmulatorHost.CreateBuilder([$"--{ProductFolderOptions.ConfigurationSectionName}:{nameof(ProductFolderOptions.Name)}=RevitLookup.Tests"]);
        builder.Services.RemoveAll<IHostedService>();

        // Act
        EmulatorHost.Start(builder);
        var settings = await EmulatorHost.GetService<GitHubSettingsClient>().ReadAsync(cancellationToken);
        var session = EmulatorHost.GetService<DesktopSession>();
        await session.RestartAsync(revitVersion: 2026);
        EmulatorHost.Stop();

        // Assert
        await Assert.That(settings).IsEqualTo(new GitHubSettings());
        await Assert.That(session.Addin.Revit.Session.RevitVersion).IsEqualTo(2026);
    }

    private static string GetProductFolderName()
    {
        using var services = EmulatorHost.CreateBuilder([]).Services.BuildServiceProvider();

        return services.GetRequiredService<IOptions<ProductFolderOptions>>().Value.Name;
    }
}

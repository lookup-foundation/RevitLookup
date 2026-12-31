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

using Installer.Updater;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.ServiceDefaults.Folders;
using static Installer.Updater.WindowsInstaller;
using Host = Installer.Updater.Host;

namespace Installer.Tests.Updater;

internal sealed class HostTests
{
    [Test]
    public async Task CreateBuilder_ValidatedServices_ResolveInstaller()
    {
        // Arrange
        using var installation = new TestInstallation();
        var builder = Host.CreateBuilder(installation.CommandLine, Environments.Production);
        builder.Services.Replace(ServiceDescriptor.Singleton(installation.Folders));

        // Act
        await using var services = builder.Services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        // Assert
        await Assert.That(services.GetRequiredService<UpdateInstaller>()).IsNotNull();
        await Assert.That(services.GetRequiredService<UpdateStore>().Folder).IsEqualTo(Path.GetDirectoryName(installation.PackagePath));
    }

    [Test]
    [NotInParallel(ProductFolderOptions.NameVariable)]
    [Arguments("Production", "RevitLookup")]
    [Arguments("Development", "RevitLookup.Custom")]
    public async Task CreateBuilder_EnvironmentVariable_IsUsedOnlyOutsideProduction(string environmentName, string expectedName)
    {
        // Arrange
        using var installation = new TestInstallation();
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, "RevitLookup.Custom");
        var builder = Host.CreateBuilder(installation.CommandLine, environmentName);
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, null);

        // Act
        await using var services = builder.Services.BuildServiceProvider();

        // Assert
        await Assert.That(services.GetRequiredService<IOptions<ProductFolderOptions>>().Value.Name).IsEqualTo(expectedName);
    }

    [Test]
    public async Task Run_InstalledPackage_ReturnsExitCodeAndWritesLogFile(CancellationToken cancellationToken)
    {
        // Arrange
        using var installation = new TestInstallation();
        installation.Install = static () => SuccessRestartRequired;
        int exitCode;

        // Act
        using (var host = installation.CreateHost())
        {
            exitCode = Host.Run(host);
        }

        var log = await File.ReadAllTextAsync(Directory.GetFiles(installation.Folders.LogPath, "Updater-*.log").Single(), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(exitCode).IsEqualTo(SuccessRestartRequired);
            await Assert.That(installation.TakeResult()).IsEqualTo(new InstallationResult { ExitCode = SuccessRestartRequired, IsPostponed = true });
            await Assert.That(log).Contains("The installation ended with the exit code 3010");
        }
    }
}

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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RevitLookup.Cli.Background;
using RevitLookup.Cli.Commands;
using RevitLookup.Contracts.Background;
using RevitLookup.Ipc.Pipes;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Testing.Timing;
using RevitLookup.Updates;
using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Releases;

namespace RevitLookup.Cli.Tests.Background;

internal sealed class BackgroundHostTests
{
    private static readonly InstalledProduct Product = new(new ReleaseVersion(Major: 2027, Minor: 1, Patch: 0, IsPreview: false), InstallationKind.SingleUser);

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CreateBuilder_ValidatedServices_ResolveUpdatesOnlyInInstallation(bool isInstalled)
    {
        // Arrange
        var builder = BackgroundHost.CreateBuilder("2027", isInstalled ? Product : null, Environments.Production);
        builder.Services.AddSingleton(Options.Create(new ProductFolderOptions { RoamingDataPath = "Roaming", LocalDataPath = "Local" }));

        // Act
        await using var services = builder.Services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        var hostedServices = services.GetServices<IHostedService>().ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(hostedServices.OfType<BackgroundServer>()).HasSingleItem();
            await Assert.That(hostedServices.OfType<IdleExitService>()).HasSingleItem();
            await Assert.That(services.GetService<UpdateService>() is not null).IsEqualTo(isInstalled).Because("a test and the emulator start the output of the build");
        }
    }

    [Test]
    [NotInParallel(GitHubOptions.AddressVariable)]
    [Arguments("Production", "RevitLookup", "https://api.github.com/")]
    [Arguments("Development", null, "http://localhost:5000/")]
    public async Task CreateBuilder_EnvironmentVariables_AreUsedOnlyOutsideProduction(string environmentName, string? expectedFolderName, string expectedAddress)
    {
        // Arrange
        expectedFolderName ??= Environment.GetEnvironmentVariable(ProductFolderOptions.NameVariable);
        Environment.SetEnvironmentVariable(GitHubOptions.AddressVariable, "http://localhost:5000");
        var builder = BackgroundHost.CreateBuilder("2027", Product, environmentName);
        Environment.SetEnvironmentVariable(GitHubOptions.AddressVariable, null);

        // Act
        await using var services = builder.Services.BuildServiceProvider();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(services.GetRequiredService<IOptions<ProductFolderOptions>>().Value.Name).IsEqualTo(expectedFolderName);
            await Assert.That(services.GetRequiredService<IOptions<GitHubOptions>>().Value.Address.AbsoluteUri).IsEqualTo(expectedAddress);
        }
    }

    [Test]
    public async Task CreateBuilder_Production_WritesLogFile()
    {
        // Arrange
        var folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.");
        var folders = new ProductFolderOptions { RoamingDataPath = folder.FullName, LocalDataPath = folder.FullName };
        var builder = BackgroundHost.CreateBuilder("2027", product: null, Environments.Production);
        builder.Services.AddSingleton(Options.Create(folders));

        // Act
        await using (var services = builder.Services.BuildServiceProvider())
        {
            services.GetRequiredService<ILogger<BackgroundHostTests>>().LogInformation("The process is started");
        }

        var files = Directory.GetFiles(folders.LogPath, "Background-*.log");
        folder.Delete(recursive: true);

        // Assert
        await Assert.That(files).HasSingleItem();
    }

    [Test]
    public async Task Run_FiveMinutesAfterLastConnection_Ends(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var isEndedWithConnection = registry.EndsWithin(TimeSpan.FromMinutes(10));
        revit.Dispose();
        await Polling.WaitUntilAsync(() => registry.EndsWithin(TimeSpan.FromMinutes(5)), cancellationToken);

        // Assert
        await Assert.That(isEndedWithConnection).IsFalse();
    }

    [Test]
    public async Task Run_LessThanFiveMinutesAfterLastConnection_Continues(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await TestRegistry.WaitForSessionsAsync(registry.RevitVersion, static sessions => sessions.Count == 0, cancellationToken);

        // Act
        var isEnded = registry.EndsWithin(TimeSpan.FromSeconds(299));

        // Assert
        await Assert.That(isEnded).IsFalse();
    }

    [Test]
    public async Task Run_FailedConnection_LogsItAndAcceptsNextOne(CancellationToken cancellationToken)
    {
        // Arrange
        var connectionCount = 0;
        using var registry = new TestRegistry(configure: services => services.Replace(ServiceDescriptor.Singleton<Func<IClientConnector, ISessionRegistry>>(provider => connector => ++connectionCount == 1
            ? throw new InvalidOperationException("The connection has no registry.")
            : new BackgroundConnection(provider.GetRequiredService<SessionRegistry>(), updates: null, connector))));

        await using var pipe = await PipeClient.ConnectAsync(BackgroundPipeName.Create(registry.RevitVersion), TimeSpan.FromSeconds(30), cancellationToken);

        // Act
        var readByteCount = await pipe.ReadAsync(new byte[1], cancellationToken);
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        registry.Stop();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(readByteCount).IsEqualTo(0).Because("the background process closes the pipe");
            await Assert.That(await registry.ReadLogAsync(cancellationToken)).Contains("System.InvalidOperationException: The connection has no registry.");
        }
    }

    [Test]
    public async Task Run_StopWithOpenConnection_WaitsForItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        var sessions = new SlowSessionRegistry();
        using var registry = new TestRegistry(configure: services => services.Replace(ServiceDescriptor.Singleton<Func<IClientConnector, ISessionRegistry>>(_ => _ => sessions.Open())));
        await using var pipe = await PipeClient.ConnectAsync(BackgroundPipeName.Create(registry.RevitVersion), TimeSpan.FromSeconds(30), cancellationToken);
        await sessions.Opened.WaitAsync(cancellationToken);

        // Act
        registry.Stop();

        // Assert
        await Assert.That(sessions.IsClosed).IsTrue();
    }

    [Test]
    public async Task Run_RunningProcess_WaitsForItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        var firstRegistry = new TestRegistry();
        await firstRegistry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        using var secondRegistry = new TestRegistry(revitVersion: firstRegistry.RevitVersion);
        var result = await firstRegistry.RunAsync(["session", "list"], cancellationToken);
        firstRegistry.Dispose();
        await secondRegistry.OpenRevitAsync(processId: 200, cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(CommandLine.Success);
        await Assert.That(secondRegistry.IsRunning).IsTrue();
    }
}

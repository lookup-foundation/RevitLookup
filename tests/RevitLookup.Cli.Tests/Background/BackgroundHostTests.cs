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
using RevitLookup.Contracts.Pipes;
using RevitLookup.Contracts.Updates;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Contracts.Updates.Releases;
using RevitLookup.ServiceDefaults.Folders;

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
        builder.Services.Replace(ServiceDescriptor.Singleton(new ProductFolders { RoamingPath = "Roaming", LocalPath = "Local" }));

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
        var folders = new ProductFolders { RoamingPath = folder.FullName, LocalPath = folder.FullName };
        var builder = BackgroundHost.CreateBuilder("2027", product: null, Environments.Production);
        builder.Services.Replace(ServiceDescriptor.Singleton(folders));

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
        using var table = new TestTable();
        var revit = await table.OpenRevitAsync(processId: 100, cancellationToken);
        await Assert.That(table.IsRunning).IsTrue();

        // Act
        table.TimeProvider.Advance(TimeSpan.FromMinutes(10));
        var result = await table.RunAsync(["session", "list"], cancellationToken);
        revit.Dispose();

        await TestTable.WaitAsync(() =>
        {
            table.TimeProvider.Advance(TimeSpan.FromMinutes(5));

            return !table.IsRunning;
        }, cancellationToken);

        // Assert
        await Assert.That(result.Error).IsEmpty().Because("the open connection prevents the end");
    }

    [Test]
    public async Task Run_LessThanFiveMinutesWithoutConnection_AcceptsNextOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        await TestTable.WaitForSessionsAsync(table.RevitVersion, static sessions => sessions.Count == 0, cancellationToken);

        // Act
        table.TimeProvider.Advance(TimeSpan.FromMinutes(5) - TimeSpan.FromTicks(1));
        await table.OpenRevitAsync(processId: 100, cancellationToken);

        // Assert
        await Assert.That(table.IsRunning).IsTrue();
    }

    [Test]
    public async Task Run_FailedConnection_LogsItAndAcceptsNextOne(CancellationToken cancellationToken)
    {
        // Arrange
        var connectionCount = 0;
        using var table = new TestTable(configure: services => services.Replace(ServiceDescriptor.Singleton<Func<IClientConnector, ISessionTable>>(provider => connector => ++connectionCount == 1
            ? throw new InvalidOperationException("The connection has no table.")
            : new TableConnection(provider.GetRequiredService<SessionTable>(), updates: null, connector))));

        await using var pipe = await PipeClient.ConnectAsync(BackgroundPipeName.Create(table.RevitVersion), TimeSpan.FromSeconds(30), cancellationToken);

        // Act
        var readByteCount = await pipe.ReadAsync(new byte[1], cancellationToken);
        await table.OpenRevitAsync(processId: 100, cancellationToken);
        table.Stop();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(readByteCount).IsEqualTo(0).Because("the background process closes the pipe");
            await Assert.That(await table.ReadLogAsync(cancellationToken)).Contains("System.InvalidOperationException: The connection has no table.");
        }
    }

    [Test]
    public async Task Run_StopWithOpenConnection_WaitsForItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        var sessions = new SlowSessionTable();
        using var table = new TestTable(configure: services => services.Replace(ServiceDescriptor.Singleton<Func<IClientConnector, ISessionTable>>(_ => _ => sessions.Open())));
        await using var pipe = await PipeClient.ConnectAsync(BackgroundPipeName.Create(table.RevitVersion), TimeSpan.FromSeconds(30), cancellationToken);
        await sessions.Opened.WaitAsync(cancellationToken);

        // Act
        table.Stop();

        // Assert
        await Assert.That(sessions.IsClosed).IsTrue();
    }

    [Test]
    public async Task Run_RunningProcess_WaitsForItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        var firstTable = new TestTable();
        await firstTable.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        using var secondTable = new TestTable(revitVersion: firstTable.RevitVersion);
        var result = await firstTable.RunAsync(["session", "list"], cancellationToken);
        firstTable.Dispose();
        await secondTable.OpenRevitAsync(processId: 200, cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(CommandLine.Success);
        await Assert.That(secondTable.IsRunning).IsTrue();
    }
}

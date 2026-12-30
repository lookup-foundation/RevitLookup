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

using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Folders;
using RevitLookup.Contracts.Updates.Releases;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Settings;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.Updates;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Revit.Tests;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class EmulatorHostTests
{
    [Test]
    public async Task CreateBuilder_ValidatedServices_ResolveWindow()
    {
        // Arrange
        var builder = EmulatorHost.CreateBuilder([]);
        await using var services = builder.Services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        // Act
        var window = services.GetRequiredService<ControlPanelWindow>();

        // Assert
        await Assert.That(window.DataContext).IsTypeOf<ControlPanelViewModel>();
    }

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
    public async Task CreateBuilder_AddressOfServer_ReplacesServerInProcess(CancellationToken cancellationToken)
    {
        // Arrange
        using var server = GitHubServer.Start();
        server.Settings = new GitHubSettings { HasNewVersion = true };
        await using var services = EmulatorHost.CreateBuilder([$"--GitHub:Address={server.Address}"]).Services.BuildServiceProvider();

        // Act
        var page = await services.GetRequiredService<IReleaseSource>().ReadPagesAsync(cancellationToken).FirstAsync(cancellationToken);
        var settings = await services.GetRequiredService<GitHubSettingsClient>().ReadAsync(cancellationToken);

        // Assert
        await Assert.That(page[0].Name).IsEqualTo("1.1.0");
        await Assert.That(settings.HasNewVersion).IsTrue();
    }

    [Test]
    public async Task Start_ControlPanelCloses_EndsApplication()
    {
        // Arrange
        using var desktop = new ClassicDesktopStyleApplicationLifetime();
        var application = new App { ApplicationLifetime = desktop };
        var builder = EmulatorHost.CreateBuilder([]);
        builder.Services.RemoveAll<IHostedService>();
        EmulatorHost.Start(builder);

        // Act
        application.OnFrameworkInitializationCompleted();
        var mainWindow = desktop.MainWindow;
        Dispatcher.UIThread.Post(mainWindow!.Close);
        var exitCode = desktop.Start();
        EmulatorHost.Stop();

        // Assert
        await Assert.That(mainWindow).IsTypeOf<ControlPanelWindow>();
        await Assert.That(exitCode).IsEqualTo(0);
    }

    private static string GetProductFolderName()
    {
        using var services = EmulatorHost.CreateBuilder([]).Services.BuildServiceProvider();

        return services.GetRequiredService<IOptions<ProductFolderOptions>>().Value.Name;
    }
}

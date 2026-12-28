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
using RevitLookup.Contracts.Folders;
using RevitLookup.Playground.ControlPanel;
using TUnit.Core.Executors;

namespace RevitLookup.Playground.Tests;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class PlaygroundHostTests
{
    [Test]
    public async Task CreateBuilder_ValidatedServices_ResolveWindow()
    {
        // Arrange
        var builder = PlaygroundHost.CreateBuilder([]);
        await using var services = builder.Services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        // Act
        var window = services.GetRequiredService<ControlPanelWindow>();

        // Assert
        await Assert.That(window.DataContext).IsTypeOf<ControlPanelViewModel>();
    }

    [Test]
    public async Task CreateBuilder_EnvironmentVariable_ReplacesFolderOfPlayground()
    {
        // Act
        var defaultName = GetProductFolderName();
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, "RevitLookup.Custom");
        var customName = GetProductFolderName();
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, null);

        // Assert
        await Assert.That(defaultName).IsEqualTo("RevitLookup.Playground");
        await Assert.That(customName).IsEqualTo("RevitLookup.Custom");
    }

    [Test]
    public async Task Start_ControlPanelCloses_EndsApplication()
    {
        // Arrange
        using var desktop = new ClassicDesktopStyleApplicationLifetime();
        var application = new App { ApplicationLifetime = desktop };
        var builder = PlaygroundHost.CreateBuilder([]);
        builder.Services.RemoveAll<IHostedService>();
        PlaygroundHost.Start(builder);

        // Act
        application.OnFrameworkInitializationCompleted();
        var mainWindow = desktop.MainWindow;
        Dispatcher.UIThread.Post(mainWindow!.Close);
        var exitCode = desktop.Start();
        PlaygroundHost.Stop();

        // Assert
        await Assert.That(mainWindow).IsTypeOf<ControlPanelWindow>();
        await Assert.That(exitCode).IsEqualTo(0);
    }

    private static string GetProductFolderName()
    {
        using var services = PlaygroundHost.CreateBuilder([]).Services.BuildServiceProvider();

        return services.GetRequiredService<IOptions<ProductFolderOptions>>().Value.Name;
    }
}

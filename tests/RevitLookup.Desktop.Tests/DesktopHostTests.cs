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
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RevitLookup.Contracts.Folders;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class DesktopHostTests
{
    [Test]
    public async Task CreateBuilder_ValidatedServices_ResolveWindowWithEachSection(CancellationToken cancellationToken)
    {
        // Arrange
        using var addin = new EmulatedAddin(revitVersion: 2027, ModelSize.Empty, TimeProvider.System, NullLoggerFactory.Instance);
        var builder = DesktopHost.CreateBuilder(_ => Task.FromResult(addin.Connect()), Environments.Production);
        builder.Services.Replace(ServiceDescriptor.Singleton(new ProductFolders { RoamingPath = "Roaming", LocalPath = "Local", WpfPath = "Wpf" }));
        await using var services = builder.Services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await services.GetRequiredService<AddinConnection>().StartAsync(cancellationToken);

        await using var scope = services.CreateAsyncScope();

        // Act
        var window = scope.ServiceProvider.GetRequiredService<MainWindow>();
        var sections = scope.ServiceProvider.GetServices<SectionViewModel>().Select(section => section.Section);

        // Assert
        await Assert.That(window.DataContext).IsTypeOf<MainViewModel>();
        await Assert.That(sections).IsEquivalentTo(Enum.GetValues<Section>());
    }

    [Test]
    [Arguments("Production", "RevitLookup")]
    [Arguments("Development", "RevitLookup.Custom")]
    public async Task CreateBuilder_EnvironmentVariableOfProductFolder_IsUsedOnlyOutsideProduction(string environmentName, string expectedName)
    {
        // Arrange
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, "RevitLookup.Custom");
        var builder = DesktopHost.CreateBuilder(_ => throw new NotSupportedException(), environmentName);
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, null);

        // Act
        await using var services = builder.Services.BuildServiceProvider();
        var folders = services.GetRequiredService<ProductFolders>();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(folders.RoamingPath).IsEqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LookupFoundation", expectedName));
            await Assert.That(folders.LocalPath).IsEqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LookupFoundation", expectedName));
            await Assert.That(folders.WpfPath).IsEqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), expectedName));
        }
    }

    [Test]
    [Arguments("Production", "RevitLookup")]
    [Arguments("Development", "RevitLookup.Playground")]
    public async Task CreateBuilder_WithoutConfiguredName_UsesFolderOfEnvironment(string environmentName, string expectedName)
    {
        // Arrange
        var builder = DesktopHost.CreateBuilder(_ => throw new NotSupportedException(), environmentName);

        // Act
        await using var services = builder.Services.BuildServiceProvider();

        // Assert
        await Assert.That(services.GetRequiredService<IOptions<ProductFolderOptions>>().Value.Name).IsEqualTo(expectedName);
    }

    [Test]
    [Arguments("")]
    [Arguments("../RevitLookup")]
    [Arguments("RevitLookup/Playground")]
    public async Task CreateBuilder_NameWithPath_Throws(string name)
    {
        // Arrange
        var builder = DesktopHost.CreateBuilder(_ => throw new NotSupportedException(), Environments.Production);
        builder.Configuration[$"{ProductFolderOptions.ConfigurationSectionName}:{nameof(ProductFolderOptions.Name)}"] = name;
        await using var services = builder.Services.BuildServiceProvider();

        // Act & Assert
        await Assert.That(() => services.GetRequiredService<ProductFolders>()).Throws<OptionsValidationException>();
    }
}

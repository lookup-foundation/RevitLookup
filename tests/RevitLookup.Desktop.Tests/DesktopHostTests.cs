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
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.ServiceDefaults.Folders;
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
        var builder = DesktopHost.CreateBuilder(pipeName: string.Empty, Environments.Production);
        builder.Services.Replace(ServiceDescriptor.Singleton<Func<CancellationToken, Task<Stream>>>(_ => Task.FromResult(addin.Connect())));
        builder.Services.AddSingleton(Options.Create(new ProductFolderOptions { RoamingDataPath = "Roaming", LocalDataPath = "Local" }));
        await using var services = builder.Services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        await services.GetRequiredService<AddinConnection>().WaitForStartAsync(cancellationToken);

        await using var scope = services.CreateAsyncScope();

        // Act
        var window = scope.ServiceProvider.GetRequiredService<LookupWindow>();
        var sections = scope.ServiceProvider.GetServices<SectionViewModel>().Select(section => section.Section);

        // Assert
        await Assert.That(window.DataContext).IsTypeOf<LookupWindowViewModel>();
        await Assert.That(sections).IsEquivalentTo(Enum.GetValues<Section>());
    }

    [Test]
    [Arguments("Production", "RevitLookup")]
    [Arguments("Development", "RevitLookup.Custom")]
    public async Task CreateBuilder_EnvironmentVariableOfProductFolder_IsUsedOnlyOutsideProduction(string environmentName, string expectedName)
    {
        // Arrange
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, "RevitLookup.Custom");
        var builder = DesktopHost.CreateBuilder(pipeName: string.Empty, environmentName);
        Environment.SetEnvironmentVariable(ProductFolderOptions.NameVariable, null);

        // Act
        await using var services = builder.Services.BuildServiceProvider();
        var productFolder = services.GetRequiredService<IOptions<ProductFolderOptions>>().Value;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(productFolder.RoamingDataPath).IsEqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LookupFoundation", expectedName));
            await Assert.That(productFolder.LocalDataPath).IsEqualTo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LookupFoundation", expectedName));
        }
    }

    [Test]
    [Arguments("Production", "RevitLookup")]
    [Arguments("Development", "RevitLookup.Playground")]
    public async Task CreateBuilder_WithoutConfiguredName_UsesFolderOfEnvironment(string environmentName, string expectedName)
    {
        // Arrange
        var builder = DesktopHost.CreateBuilder(pipeName: string.Empty, environmentName);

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
        var builder = DesktopHost.CreateBuilder(pipeName: string.Empty, Environments.Production);
        builder.Configuration[$"{ProductFolderOptions.ConfigurationSectionName}:{nameof(ProductFolderOptions.Name)}"] = name;
        await using var services = builder.Services.BuildServiceProvider();

        // Act & Assert
        await Assert.That(() => services.GetRequiredService<IOptions<ProductFolderOptions>>().Value).Throws<OptionsValidationException>();
    }
}

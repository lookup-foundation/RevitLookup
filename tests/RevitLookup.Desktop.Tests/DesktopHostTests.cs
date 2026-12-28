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
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground;
using RevitLookup.Playground.Model.Elements;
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
        using var addin = new EmulatedAddin(revitVersion: 2027, ModelSize.Empty, TimeProvider.System, NullLogger.Instance);
        var folders = new ProductFolders { RoamingPath = "Roaming", LocalPath = "Local" };
        var builder = DesktopHost.CreateBuilder(_ => Task.FromResult(addin.Connect()), folders);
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
}

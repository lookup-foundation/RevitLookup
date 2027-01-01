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

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Playground.Addins;
using RevitLookup.Playground.Emulators;

namespace RevitLookup.Playground.Tests.Addins;

internal sealed class RevitAddinRegistrationTests
{
    [Test]
    public async Task AddRevitAddins_InstalledVersion_ReceivesAddressOfEmulatedGitHub(CancellationToken cancellationToken)
    {
        // Arrange
        var builder = DistributedApplication.CreateBuilder(new DistributedApplicationOptions { DisableDashboard = true });
        builder.Configuration["ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL"] = "http://localhost:19262";
        var gitHub = builder.AddGitHubEmulator();
        gitHub.WithEndpoint("http", static endpoint => endpoint.AllocatedEndpoint = new AllocatedEndpoint(endpoint, "localhost", port: 5080));

        // Act
        builder.AddRevitAddins([new RevitInstallation { Version = 2027, Configuration = "Debug.R27" }], gitHub);

        // Assert
        await using var application = builder.Build();
        var revit = application.Services.GetRequiredService<DistributedApplicationModel>().Resources.OfType<ExecutableResource>().Single(static resource => resource.Name == "revit-addin-2027");
        var environment = await ExecutionConfigurationBuilder.Create(revit)
            .WithEnvironmentVariablesConfig()
            .BuildAsync(application.Services.GetRequiredService<DistributedApplicationExecutionContext>(), cancellationToken: cancellationToken);

        await Assert.That(environment.EnvironmentVariables.ToDictionary()["GitHub__Address"]).IsEqualTo("http://localhost:5080");
    }
}

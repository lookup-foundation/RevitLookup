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
using Aspire.Hosting.Dotnet;
using RevitLookup.Playground.Emulator;

namespace RevitLookup.Playground.Tests.Emulator;

internal sealed class GitHubEmulatorRegistrationTests
{
    [Test]
    public async Task AddGitHubEmulator_Resource_StartsServerWithDashboard()
    {
        // Act
        await using var playground = new TestPlayground(static builder => builder.AddGitHubEmulator());

        // Assert
        var server = playground.GetResources<DotnetProjectResource>().Single();

        using (Assert.Multiple())
        {
            await Assert.That(server.Name).IsEqualTo("github");
            await Assert.That(Path.GetFileName(server.Annotations.OfType<IProjectMetadata>().Single().ProjectPath)).IsEqualTo("RevitLookup.Playground.GitHub.csproj");
            await Assert.That(server.HasAnnotationOfType<ExplicitStartupAnnotation>()).IsFalse();
        }
    }

    [Test]
    public async Task WithGitHubEmulator_Revit_ReceivesAddressAndWaitsForServer(CancellationToken cancellationToken)
    {
        // Arrange
        await using var playground = new TestPlayground(static builder => builder.AddRevitEmulator().WithGitHubEmulator(builder.AddGitHubEmulator()));
        var resources = playground.GetResources<DotnetProjectResource>();
        var server = resources.Single(static resource => resource.Name == "github");
        var revit = resources.Single(static resource => resource.Name == "revit");
        var endpoint = server.Annotations.OfType<EndpointAnnotation>().Single();
        endpoint.AllocatedEndpoint = new AllocatedEndpoint(endpoint, "localhost", port: 5080);

        // Act
        var environment = await playground.ReadEnvironmentAsync(revit, cancellationToken);

        // Assert
        await Assert.That(environment["GitHub__Address"]).IsEqualTo("http://localhost:5080");
        await Assert.That(revit.Annotations.OfType<WaitAnnotation>().Select(static annotation => annotation.Resource)).Contains(server);
    }
}

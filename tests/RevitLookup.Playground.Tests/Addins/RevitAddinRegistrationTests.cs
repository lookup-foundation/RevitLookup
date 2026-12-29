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

using Aspire.Hosting.ApplicationModel;
using RevitLookup.Playground.Addins;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Tests.Addins;

internal sealed class RevitAddinRegistrationTests
{
    private static readonly RevitInstallation[] Installations =
    [
        new() { Version = 2024, Configuration = "Debug.R24" },
        new() { Version = 2027, Configuration = "Debug.R27" }
    ];

    [Test]
    public async Task AddRevitAddins_InstalledVersions_WaitForStartFromDashboard()
    {
        // Act
        await using var playground = new TestPlayground(static builder => builder.AddRevitAddins(Installations));

        // Assert
        var addins = playground.GetResources<ExecutableResource>();

        using (Assert.Multiple())
        {
            await Assert.That(addins.Select(static addin => addin.Name)).IsEquivalentTo(["revit-addin-2024", "revit-addin-2027"], CollectionOrdering.Matching);
            await Assert.That(addins.All(static addin => addin.HasAnnotationOfType<ExplicitStartupAnnotation>())).IsTrue();
        }
    }

    [Test]
    public async Task AddRevitAddins_InstalledVersion_RunsAddinInItsConfiguration(CancellationToken cancellationToken)
    {
        // Arrange
        await using var playground = new TestPlayground(static builder => builder.AddRevitAddins(Installations));
        var addin = playground.GetResources<ExecutableResource>()[0];

        // Act
        var arguments = await playground.ReadArgumentsAsync(addin, cancellationToken);
        var environment = await playground.ReadEnvironmentAsync(addin, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(addin.Command).IsEqualTo("dotnet");
            await Assert.That(arguments).IsEquivalentTo(["run", "--project", Path.Combine(addin.WorkingDirectory, "RevitLookup.csproj"), "--configuration", "Debug.R24"], CollectionOrdering.Matching);
            await Assert.That(environment["ProductFolder__Name"]).IsEqualTo("RevitLookup.Playground");
            await Assert.That(environment["OTEL_EXPORTER_OTLP_ENDPOINT"]).IsEqualTo(TestPlayground.TelemetryEndpoint);
            await Assert.That(environment["OTEL_EXPORTER_OTLP_PROTOCOL"]).IsEqualTo("http/protobuf").Because("Revit 2021-2024 run on .NET Framework, whose default HTTP client can't use gRPC");
        }
    }
}

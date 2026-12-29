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

internal sealed class RevitEmulatorRegistrationTests
{
    [Test]
    public async Task AddRevitEmulator_Resource_StartsEmulatorWithDashboard()
    {
        // Act
        await using var playground = new TestPlayground(static builder => builder.AddRevitEmulator());

        // Assert
        var emulator = playground.GetResources<DotnetProjectResource>().Single();

        using (Assert.Multiple())
        {
            await Assert.That(emulator.Name).IsEqualTo("revit");
            await Assert.That(Path.GetFileName(emulator.Annotations.OfType<IProjectMetadata>().Single().ProjectPath)).IsEqualTo("RevitLookup.Playground.Revit.csproj");
            await Assert.That(emulator.HasAnnotationOfType<ExplicitStartupAnnotation>()).IsFalse();
        }
    }

    [Test]
    public async Task AddRevitEmulator_Environment_ContainsFolderAndDashboard(CancellationToken cancellationToken)
    {
        // Arrange
        await using var playground = new TestPlayground(static builder => builder.AddRevitEmulator());

        // Act
        var environment = await playground.ReadEnvironmentAsync(playground.GetResources<DotnetProjectResource>().Single(), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(environment["ProductFolder__Name"]).IsEqualTo("RevitLookup.Playground");
            await Assert.That(environment["OTEL_EXPORTER_OTLP_ENDPOINT"]).IsEqualTo(TestPlayground.TelemetryEndpoint);
            await Assert.That(environment["OTEL_EXPORTER_OTLP_PROTOCOL"]).IsEqualTo("http/protobuf");
        }
    }
}

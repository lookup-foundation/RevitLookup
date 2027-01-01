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

using RevitLookup.Cli.Sessions;
using RevitLookup.Ipc.Pipes;
using TUnit.Assertions.Enums;

namespace RevitLookup.Cli.Tests.Sessions;

internal sealed class RunningVersionsTests
{
    [Test]
    public async Task Find_TwoBackgroundProcesses_ReturnsLatestVersionFirst(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstRegistry = new TestRegistry();
        using var secondRegistry = new TestRegistry();
        await firstRegistry.OpenRevitAsync(processId: 100, cancellationToken);
        await secondRegistry.OpenRevitAsync(processId: 200, cancellationToken);
        string[] versions = [firstRegistry.RevitVersion, secondRegistry.RevitVersion];

        // Act
        var runningVersions = RunningVersions.Find().Where(versions.Contains);

        // Assert
        await Assert.That(runningVersions).IsEquivalentTo(versions.OrderDescending(StringComparer.Ordinal), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Find_OtherPipes_SkipsThem()
    {
        // Arrange
        var version = TestRegistry.CreateVersion();
        await using var client = PipeServer.Create($"RevitLookup.{version}");
        await using var otherUser = PipeServer.Create($"RevitLookup.{version}.{version}");

        // Act
        var versions = RunningVersions.Find();

        // Assert
        await Assert.That(versions).DoesNotContain(version);
    }
}

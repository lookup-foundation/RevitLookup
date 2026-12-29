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
using RevitLookup.Cli.Tests.Launcher;
using RevitLookup.Cli.Tests.Mcp;
using RevitLookup.Contracts.Pipes;
using RevitLookup.Launcher.Versions;
using TUnit.Assertions.Enums;

namespace RevitLookup.Cli.Tests.Sessions;

internal sealed class RevitVersionsTests
{
    [Test]
    public async Task Find_TwoBackgroundProcesses_ReturnsLatestVersionFirst(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstTable = new TestTable();
        using var secondTable = new TestTable();
        await firstTable.OpenRevitAsync(processId: 100, cancellationToken);
        await secondTable.OpenRevitAsync(processId: 200, cancellationToken);
        string[] versions = [firstTable.RevitVersion, secondTable.RevitVersion];

        // Act
        var runningVersions = RevitVersions.Find().Where(versions.Contains);

        // Assert
        await Assert.That(runningVersions).IsEquivalentTo(versions.OrderDescending(StringComparer.Ordinal), CollectionOrdering.Matching);
    }

    [Test]
    public async Task Find_OtherPipes_SkipsThem()
    {
        // Arrange
        var version = TestTable.CreateVersion();
        await using var client = PipeServer.Create($"RevitLookup.{version}");
        await using var otherUser = PipeServer.Create($"RevitLookup.{version}.{version}");

        // Act
        var versions = RevitVersions.Find();

        // Assert
        await Assert.That(versions).DoesNotContain(version);
    }

    [Test]
    public async Task Mcp_LauncherWithTwoVersions_ListsBoth(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstTable = new TestTable();
        using var secondTable = new TestTable();
        await firstTable.OpenRevitAsync(processId: 100, cancellationToken);
        await secondTable.OpenRevitAsync(processId: 200, cancellationToken);
        var variables = new Dictionary<string, string?> { [InstalledVersions.Variable] = $"{firstTable.RevitVersion}={CliExecutable.Path}{Path.PathSeparator}{secondTable.RevitVersion}={CliExecutable.Path}" };
        await using var agent = await TestAgent.StartAsync(variables, cancellationToken, LauncherExecutable.FilePath);

        // Act
        var sessions = await agent.CallForTextsAsync("sessions", "{}", cancellationToken);

        // Assert
        await Assert.That(sessions.IsError).IsFalse();
        await Assert.That(sessions.Texts[0]).Contains($"100\t{firstTable.RevitVersion}\t").And.Contains($"200\t{secondTable.RevitVersion}\t");
    }
}

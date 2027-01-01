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

using System.Text.Json;
using RevitLookup.Cli.Tests.Background;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Model.Documents;

namespace RevitLookup.Cli.Tests.Commands;

internal sealed class SessionListCommandTests
{
    [Test]
    public async Task SessionList_TwoOpenSessions_ListsBoth(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 200, cancellationToken);
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["session", "list"], cancellationToken);

        // Assert
        var lines = result.Output.Split(Environment.NewLine);

        using (Assert.Multiple())
        {
            await Assert.That(result.ExitCode).IsEqualTo(0);
            await Assert.That(result.Error).IsEmpty();
            await Assert.That(lines[0]).Matches("^ID +REVIT +DOCUMENTS$");
            await Assert.That(lines[1]).IsEqualTo($"100  {registry.RevitVersion}  Snowdon Towers Sample Architectural.rvt (active)");
            await Assert.That(lines[2]).IsEqualTo($"200  {registry.RevitVersion}  Snowdon Towers Sample Architectural.rvt (active)");
        }
    }

    [Test]
    public async Task SessionList_TwoVersions_ListsBoth(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstRegistry = new TestRegistry();
        using var secondRegistry = new TestRegistry();
        await firstRegistry.OpenRevitAsync(processId: 100, cancellationToken);
        await secondRegistry.OpenRevitAsync(processId: 200, cancellationToken);
        string[] versions = [secondRegistry.RevitVersion, TestRegistry.CreateVersion(), firstRegistry.RevitVersion];

        // Act
        var table = await TestRegistry.RunAsync(versions, ["session", "list"], cancellationToken);
        var json = await TestRegistry.RunAsync(versions, ["session", "list", "--json", "documents,id"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(table).IsEqualTo(new CommandResult(ExitCode: 0, $"""
                ID   REVIT                             DOCUMENTS
                200  {secondRegistry.RevitVersion}  Snowdon Towers Sample Architectural.rvt (active)
                100  {firstRegistry.RevitVersion}  Snowdon Towers Sample Architectural.rvt (active)

                """.ReplaceLineEndings(), Error: string.Empty));

            await Assert.That(json).IsEqualTo(new CommandResult(ExitCode: 0, """
                [
                    { "documents": [{ "name": "Snowdon Towers Sample Architectural.rvt", "isActive": true }], "id": 200 },
                    { "documents": [{ "name": "Snowdon Towers Sample Architectural.rvt", "isActive": true }], "id": 100 }
                ]

                """.ReplaceLineEndings(), Error: string.Empty));
        }
    }

    [Test]
    [Arguments("0.9", "2025.4.0", "2025.4.0")]
    [Arguments("2.0", "2028.0.0", null)]
    public async Task SessionList_VersionWithOtherProtocol_NamesOlderVersionAndListsOther(string protocolVersion, string productVersion, string? olderVersion, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var otherVersion = TestRegistry.CreateVersion();
        await using var background = new FakeBackground(otherVersion, new IncompatibleRegistry(protocolVersion, productVersion));
        string[] versions = [otherVersion, registry.RevitVersion];
        var error = $"Revit {otherVersion}: RevitLookup {productVersion} and {ProductVersion.Current} use different versions of the protocol. Update RevitLookup {olderVersion ?? ProductVersion.Current} and restart Revit.{Environment.NewLine}";

        // Act
        var list = await TestRegistry.RunAsync(versions, ["session", "list", "--json", "id"], cancellationToken);
        var width = await TestRegistry.RunAsync(versions, ["get", "875267.Width"], cancellationToken);
        var selectedWidth = await TestRegistry.RunAsync(versions, ["get", "875267.Width", "--session", otherVersion], cancellationToken);
        var onlyList = await TestRegistry.RunAsync([otherVersion], ["session", "list"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(list).IsEqualTo(new CommandResult(ExitCode: 0, string.Join(Environment.NewLine, "[", "    { \"id\": 100 }", "]", string.Empty), error));
            await Assert.That(width).IsEqualTo(new CommandResult(ExitCode: 0, $"{revit.GetWall(875267).Width}{Environment.NewLine}", error));
            await Assert.That(selectedWidth).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, error));
            await Assert.That(onlyList).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, error));
        }
    }

    [Test]
    public async Task SessionList_CrashedRevit_ListsOnlyOpenRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var crashedRevit = await registry.OpenRevitAsync(processId: 200, cancellationToken);

        // Act
        crashedRevit.Dispose();
        await TestRegistry.WaitForSessionsAsync(registry.RevitVersion, static sessions => sessions.Count == 1, cancellationToken);
        var result = await registry.RunAsync(["session", "list", "--json", "id"], cancellationToken);

        // Assert
        await Assert.That(result.Output).IsEqualTo("""
            [
                { "id": 100 }
            ]

            """.ReplaceLineEndings());
    }

    [Test]
    public async Task SessionList_TwoDocuments_MarksActivatedOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        revit.Addin.Revit.OpenDocument(ModelSize.Empty);

        // Act
        await TestRegistry.WaitForSessionsAsync(registry.RevitVersion, static sessions => sessions[0].Documents is [_, { IsActive: true }], cancellationToken);
        var result = await registry.RunAsync(["session", "list"], cancellationToken);
        var json = await registry.RunAsync(["session", "list", "--json", "documents"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Output).EndsWith($"  Snowdon Towers Sample Architectural.rvt, Project1 (active){Environment.NewLine}");
            await Assert.That(json.Output).Contains("""[{ "name": "Snowdon Towers Sample Architectural.rvt", "isActive": false }, { "name": "Project1", "isActive": true }]""");
        }
    }

    [Test]
    public async Task SessionList_ClosedDocument_ListsNoDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        revit.Addin.Revit.CloseDocument(revit.Addin.Revit.Session.ActiveDocument!);
        await TestRegistry.WaitForSessionsAsync(registry.RevitVersion, static sessions => sessions[0].Documents.Count == 0, cancellationToken);
        var result = await registry.RunAsync(["session", "list", "--json", "documents"], cancellationToken);

        // Assert
        using var json = JsonDocument.Parse(result.Output);
        await Assert.That(json.RootElement[0].GetProperty("documents").GetArrayLength()).IsEqualTo(0);
    }

    [Test]
    [Arguments("session list", "")]
    [Arguments("session list --json=id", "[]\n")]
    public async Task SessionList_ClosedRevit_PrintsMessage(string commandLine, string expectedOutput, CancellationToken cancellationToken)
    {
        // Act
        var result = await TestRegistry.RunAsync(["2027-closed", "2026-closed"], commandLine.Split(' '), cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, expectedOutput.ReplaceLineEndings(), $"Revit is closed. Open Revit and repeat the command.{Environment.NewLine}"));
    }

    [Test]
    public async Task SessionList_CanceledCommand_ReturnsOne(CancellationToken cancellationToken)
    {
        // Arrange
        var requested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var version = TestRegistry.CreateVersion();
        await using var background = new FakeBackground(version, new TestSessionRegistry(() =>
        {
            requested.TrySetResult();
            return new TaskCompletionSource<ListSessionsResult>().Task;
        }));

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act
        var command = TestRegistry.RunAsync([version, "2026-closed"], ["session", "list"], cancellation.Token);
        await requested.Task.WaitAsync(cancellationToken);
        await cancellation.CancelAsync();

        // Assert
        await Assert.That(await command).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, Error: string.Empty));
    }

    [Test]
    public async Task SessionList_JsonWithoutFields_ListsFields(CancellationToken cancellationToken)
    {
        // Act
        var result = await TestRegistry.RunAsync(["2027-closed"], ["session", "list", "--json"], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, string.Join(Environment.NewLine, "id", "revitVersion", "documents", string.Empty), Error: string.Empty));
    }
}

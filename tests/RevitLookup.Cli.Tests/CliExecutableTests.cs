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

using System.Diagnostics;
using System.Text.Json;
using RevitLookup.Cli.Tests.Mcp;
using RevitLookup.Contracts.Tests.Desktop;
using RevitLookup.Contracts.Tests.Telemetry;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Cli.Tests;

internal sealed class CliExecutableTests
{
    [Test]
    public async Task Run_SeparateProcess_PrintsDataAndMessagesSeparately(CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        var revit = await table.OpenRevitAsync(processId: 100, cancellationToken);
        var brickWalls = revit.Walls.Where(static wall => wall.Name.Contains("Brick", StringComparison.Ordinal)).ToArray();

        // Act
        var width = await CliExecutable.RunAsync(["get", "875267.Width", "--session", table.RevitVersion], cancellationToken);
        var walls = await CliExecutable.RunAsync(["find", "Brick", "--category", "Walls", "--limit", "1", "--json", "Name", "--session", table.RevitVersion], cancellationToken);
        var wrongCommand = await CliExecutable.RunAsync(["get"], cancellationToken);
        var missingElement = await CliExecutable.RunAsync(["get", "1", "--session", table.RevitVersion], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(width).IsEqualTo(new CommandResult(ExitCode: 0, $"{revit.GetWall(875267).Width}{Environment.NewLine}", Error: ""));
            await Assert.That(walls.Output).IsEqualTo($$"""
                [
                    { "$path": "{{brickWalls[0].Id}}", "Name": "{{brickWalls[0].Name}}" }
                ]

                """.ReplaceLineEndings());
            await Assert.That(walls.Error).IsEqualTo($"Showing 1 of {brickWalls.Length} elements. Set '--limit' to see more.{Environment.NewLine}");
            await Assert.That(wrongCommand.ExitCode).IsEqualTo(2);
            await Assert.That(wrongCommand.Output).IsEmpty();
            await Assert.That(missingElement.ExitCode).IsEqualTo(1);
            await Assert.That(missingElement.Output).IsEmpty();
        }
    }

    [Test]
    public async Task Mcp_SeparateProcess_ReadsAndChangesModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        await table.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.StartAsync(cancellationToken);

        // Act
        var change = await agent.CallForTextsAsync("set", $$"""{ "ids": [875267], "parameters": { "Mark": "W-12" }, "session": "{{table.RevitVersion}}" }""", cancellationToken);
        var mark = await agent.CallForTextsAsync("get", $$"""{ "paths": ["875267.Parameters[\"Mark\"]"], "session": "{{table.RevitVersion}}" }""", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(change.IsError).IsFalse();
            await Assert.That(mark.Texts).IsEquivalentTo(["W-12"]);
        }
    }

    [Test]
    public async Task Mcp_ToolTurnedOffInWindow_IsNotInList(CancellationToken cancellationToken)
    {
        // Arrange
        var folder = new TestProductFolder();
        var productFolder = new ProductFolderOptions { Name = folder.Name };
        await TestAgent.WriteSettingsAsync(productFolder.RoamingDataPath, """{ "disabledTools": ["run"] }""", cancellationToken);

        // Act
        string[] tools;
        await using (var agent = await TestAgent.StartAsync(cancellationToken, productFolder))
        {
            tools = await agent.ListToolsAsync(cancellationToken);
        }

        await folder.DeleteAsync(process: null);

        // Assert
        await Assert.That(tools).IsEquivalentTo(["sessions", "find", "get", "set"]);
    }

    [Test]
    public async Task Mcp_ClosedInput_EndsAndPrintsOnlyMessagesOfProtocol(CancellationToken cancellationToken)
    {
        // Arrange
        var startInfo = new ProcessStartInfo(CliExecutable.Path, ["mcp"])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = Process.Start(startInfo)!;
        var output = process.StandardOutput;

        // Act
        await process.StandardInput.WriteLineAsync("""{ "jsonrpc": "2.0", "id": 1, "method": "initialize", "params": { "protocolVersion": "2025-11-25", "capabilities": {}, "clientInfo": { "name": "test", "version": "1.0" } } }""".AsMemory(), cancellationToken);
        await process.StandardInput.FlushAsync(cancellationToken);
        var initializeResponse = await output.ReadLineAsync(cancellationToken);
        await process.StandardInput.WriteLineAsync("""{ "jsonrpc": "2.0", "method": "notifications/initialized" }""".AsMemory(), cancellationToken);
        await process.StandardInput.WriteLineAsync("""{ "jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": { "name": "get" } }""".AsMemory(), cancellationToken);
        await process.StandardInput.FlushAsync(cancellationToken);
        var callResponse = await output.ReadLineAsync(cancellationToken);
        process.StandardInput.Close();
        var rest = await output.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        // Assert
        using var initialize = JsonDocument.Parse(initializeResponse!);
        using var call = JsonDocument.Parse(callResponse!);

        using (Assert.Multiple())
        {
            await Assert.That(initialize.RootElement.GetProperty("result").GetProperty("serverInfo").GetProperty("name").GetString()).IsEqualTo("revitlookup");
            await Assert.That(call.RootElement.GetProperty("id").GetInt32()).IsEqualTo(2);
            await Assert.That(rest).IsEmpty();
            await Assert.That(await process.StandardError.ReadToEndAsync(cancellationToken)).IsEmpty();
            await Assert.That(process.ExitCode).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Background_ResourceOfPlayground_SendsLogUnderNameOfResource(CancellationToken cancellationToken)
    {
        // Arrange
        using var telemetry = new TelemetryEndpoint();
        var revitVersion = TestTable.CreateVersion();
        var startInfo = new ProcessStartInfo(CliExecutable.Path, ["background", revitVersion]);
        telemetry.AddTo(startInfo.Environment, "revit-addin-2027");

        // Act
        using var process = Process.Start(startInfo)!;
        var records = await telemetry.ReceiveAsync(cancellationToken);
        process.Kill();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(records.Path).IsEqualTo("/v1/logs");
            await Assert.That(records.Body).Contains("revit-addin-2027-cli");
            await Assert.That(records.Body).Contains($"The background process of Revit {revitVersion} is started");
        }
    }
}

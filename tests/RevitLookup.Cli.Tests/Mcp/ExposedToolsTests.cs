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
using ModelContextProtocol.Protocol;

namespace RevitLookup.Cli.Tests.Mcp;

internal sealed class ExposedToolsTests
{
    [Test]
    [Arguments("2025-11-25")]
    [Arguments("2026-07-28")]
    public async Task ListTools_ChangedSettingsOfRunningServer_NotifiesClient(string protocolVersion, CancellationToken cancellationToken)
    {
        // Arrange
        await using var agent = await TestAgent.ConnectAsync(["2027-closed"], TimeProvider.System, cancellationToken, protocolVersion: protocolVersion);
        await using var subscription = await ToolListSubscription.CreateAsync(agent.Client, cancellationToken);

        // Act
        var initialTools = await agent.ListToolsAsync(cancellationToken);
        await agent.WriteSettingsAsync("""{ "disabledTools": ["set", "run"] }""", cancellationToken);
        await subscription.WaitAsync(cancellationToken);
        var limitedTools = await agent.ListToolsAsync(cancellationToken);
        await agent.WriteSettingsAsync("""{ "disabledTools": [] }""", cancellationToken);
        await subscription.WaitAsync(cancellationToken);
        var restoredTools = await agent.ListToolsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(initialTools).IsEquivalentTo(["sessions", "find", "get", "set", "run"]);
            await Assert.That(limitedTools).IsEquivalentTo(["sessions", "find", "get"]);
            await Assert.That(restoredTools).IsEquivalentTo(["sessions", "find", "get", "set", "run"]);
        }
    }

    [Test]
    public async Task ListTools_DeletedSettingsOfRunningServer_NotifiesClient(CancellationToken cancellationToken)
    {
        // Arrange
        await using var agent = await TestAgent.ConnectAsync(["2027-closed"], TimeProvider.System, cancellationToken, """{ "disabledTools": ["set", "run"] }""");
        await using var subscription = await ToolListSubscription.CreateAsync(agent.Client, cancellationToken);

        // Act
        var limitedTools = await agent.ListToolsAsync(cancellationToken);
        agent.DeleteSettings();
        await subscription.WaitAsync(cancellationToken);
        var restoredTools = await agent.ListToolsAsync(cancellationToken);

        // Assert
        await Assert.That(limitedTools).IsEquivalentTo(["sessions", "find", "get"]);
        await Assert.That(restoredTools).IsEquivalentTo(["sessions", "find", "get", "set", "run"]);
    }

    [Test]
    public async Task Call_ToolOfPreviousList_ReturnsErrorWithoutChange(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await registry.RunAsync(["set", "875267", "--parameter", "Mark=W-1"], cancellationToken);
        await using var agent = await TestAgent.ConnectAsync(registry.RevitVersion, cancellationToken);
        await agent.ListToolsAsync(cancellationToken);
        var arguments = new Dictionary<string, JsonElement> { ["ids"] = JsonElement.Parse("[875267]"), ["parameters"] = JsonElement.Parse("""{ "Mark": "W-2" }""") };

        // Act
        await agent.WriteSettingsAsync("""{ "disabledTools": ["set"] }""", cancellationToken);
        var result = await agent.Client.CallToolAsync(new CallToolRequestParams { Name = "set", Arguments = arguments }, cancellationToken);
        var mark = await agent.CallForTextsAsync("get", """{ "paths": ["875267.Parameters['Mark']"] }""", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.IsError).IsTrue();
            await Assert.That(((TextContentBlock)result.Content.Single()).Text).IsEqualTo("The tool 'set' is off. Turn it on in RevitLookup: Settings > MCP Server > Exposed Tools.");
            await Assert.That(mark.Texts).IsEquivalentTo(["W-1"]);
        }
    }

    [Test]
    [Arguments("""{ "disabledTools": ["set", "run", "removed"] }""")]
    [Arguments("""{ "disabledTools": """)]
    [Arguments("""{ "disabledTools": "set" }""")]
    [Arguments("null")]
    [Arguments("")]
    public async Task ListTools_DisabledToolsOrDamagedFile_ContainsOnlyToolsThatRead(string settings, CancellationToken cancellationToken)
    {
        // Arrange
        await using var agent = await TestAgent.ConnectAsync(["2027-closed"], TimeProvider.System, cancellationToken, settings);

        // Act
        var tools = await agent.Client.ListToolsAsync(cancellationToken: cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(tools.Select(static tool => tool.Name)).IsEquivalentTo(["sessions", "find", "get"]);
            await Assert.That(tools.Where(static tool => tool.ProtocolTool.Annotations is not { ReadOnlyHint: true })).IsEmpty();
        }
    }
}

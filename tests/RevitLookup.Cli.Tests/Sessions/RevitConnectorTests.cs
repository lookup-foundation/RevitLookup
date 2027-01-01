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

using Microsoft.Extensions.Time.Testing;
using RevitLookup.Cli.Background;
using RevitLookup.Cli.Commands;
using RevitLookup.Cli.Sessions;
using RevitLookup.Cli.Tests.Background;
using RevitLookup.Cli.Tests.Mcp;
using RevitLookup.Cli.Tests.Scripts;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Ipc.Background;
using RevitLookup.Testing.Timing;

namespace RevitLookup.Cli.Tests.Sessions;

internal sealed class RevitConnectorTests
{
    private const string Header = "ID\tREVIT\tDOCUMENTS";
    private const string Document = "Snowdon Towers Sample Architectural.rvt (active)";
    private const string WidthArguments = """{ "paths": ["875267.Width"] }""";

    [Test]
    public async Task Sessions_TwoVersions_SelectsEachById(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstRegistry = new TestRegistry();
        using var secondRegistry = new TestRegistry();
        await firstRegistry.OpenRevitAsync(processId: 200, cancellationToken);
        await secondRegistry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync([firstRegistry.RevitVersion, secondRegistry.RevitVersion], TimeProvider.System, cancellationToken);

        // Act
        var sessions = await agent.CallForTextsAsync("sessions", "{}", cancellationToken);
        await agent.CallAsync("set", """{ "ids": [875267], "parameters": { "Mark": "W-1" }, "session": "200" }""", cancellationToken);
        await agent.CallAsync("set", """{ "ids": [875267], "parameters": { "Mark": "W-2" }, "session": "100" }""", cancellationToken);
        var firstMark = await firstRegistry.RunAsync(["get", "875267.Parameters['Mark']"], cancellationToken);
        var secondMark = await secondRegistry.RunAsync(["get", "875267.Parameters['Mark']"], cancellationToken);
        var withoutSession = await agent.CallForTextsAsync("get", WidthArguments, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(sessions.Texts).IsEquivalentTo([$"{Header}\n200\t{firstRegistry.RevitVersion}\t{Document}\n100\t{secondRegistry.RevitVersion}\t{Document}"]);
            await Assert.That(firstMark.Output).IsEqualTo($"W-1{Environment.NewLine}");
            await Assert.That(secondMark.Output).IsEqualTo($"W-2{Environment.NewLine}");
            await Assert.That(withoutSession.IsError).IsTrue();
            await Assert.That(withoutSession.Texts[0].ReplaceLineEndings("\n")).IsEqualTo($"{sessions.Texts[0]}\n\nSeveral Revit sessions are open. Select one with 'session'.");
        }
    }

    [Test]
    public async Task Sessions_RevitOfOtherVersionOpensAndCloses_ChangesNextList(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstRegistry = new TestRegistry();
        using var secondRegistry = new TestRegistry();
        await firstRegistry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var agent = await TestAgent.ConnectAsync([firstRegistry.RevitVersion, secondRegistry.RevitVersion], TimeProvider.System, cancellationToken);

        // Act
        var before = await agent.CallForTextsAsync("sessions", "{}", cancellationToken);
        var revit = await secondRegistry.OpenRevitAsync(processId: 200, cancellationToken);
        var opened = await agent.CallForTextsAsync("sessions", "{}", cancellationToken);
        revit.Dispose();
        await TestRegistry.WaitForSessionsAsync(secondRegistry.RevitVersion, static sessions => sessions.Count == 0, cancellationToken);
        var closed = await agent.CallForTextsAsync("sessions", "{}", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(before.Texts).IsEquivalentTo([$"{Header}\n100\t{firstRegistry.RevitVersion}\t{Document}"]);
            await Assert.That(opened.Texts).IsEquivalentTo([$"{before.Texts[0]}\n200\t{secondRegistry.RevitVersion}\t{Document}"]);
            await Assert.That(closed.Texts).IsEquivalentTo(before.Texts);
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Connect_RevitClosesDuringCall_FailsAndOtherVersionContinues(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstRegistry = new TestRegistry();
        using var secondRegistry = new TestRegistry();
        await firstRegistry.OpenRevitAsync(processId: 100, cancellationToken);
        var revit = await secondRegistry.OpenRevitAsync(processId: 200, cancellationToken);
        string[] versions = [firstRegistry.RevitVersion, secondRegistry.RevitVersion];
        using var script = new ScriptFile("""
                                          while (true)
                                          {
                                              Console.WriteLine("Running");
                                          }
                                          """);

        await using var output = new WatchedWriter("Running");
        await using var error = new StringWriter();

        // Act
        var command = CommandLine.RunAsync(["run", script.Path, "--session", "200"], new RevitConnector(() => versions, TimeProvider.System), output, error, TextWriter.Null, cancellationToken);
        await output.Printed.WaitAsync(cancellationToken);
        revit.Dispose();
        var exitCode = await command;
        await TestRegistry.WaitForSessionsAsync(secondRegistry.RevitVersion, static sessions => sessions.Count == 0, cancellationToken);
        var otherVersion = await TestRegistry.RunAsync(versions, ["get", "875267.Width"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(exitCode).IsEqualTo(1);
            await Assert.That(error.ToString()).IsEqualTo($"Revit closed the connection. Open Revit and repeat the command.{Environment.NewLine}");
            await Assert.That(otherVersion.ExitCode).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Sessions_DifferentMajorVersion_NamesReasonAndListsOtherVersion(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var newerVersion = TestRegistry.CreateVersion();
        await using var background = new FakeBackground(newerVersion, new IncompatibleRegistry("2.0", "2028.0.0"));
        await using var agent = await TestAgent.ConnectAsync([newerVersion, registry.RevitVersion], TimeProvider.System, cancellationToken);
        var reason = $"Revit {newerVersion}: RevitLookup 2028.0.0 and {ProductVersion.Current} use different versions of the protocol. Update RevitLookup {ProductVersion.Current} and restart Revit.";

        // Act
        var sessions = await agent.CallForTextsAsync("sessions", "{}", cancellationToken);
        var selectedVersion = await agent.CallForTextsAsync("get", $$"""{ "paths": ["875267.Width"], "session": "{{newerVersion}}" }""", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(sessions.IsError).IsFalse();
            await Assert.That(sessions.Texts).IsEquivalentTo([$"{Header}\n100\t{registry.RevitVersion}\t{Document}", reason]);
            await Assert.That(selectedVersion.IsError).IsTrue();
            await Assert.That(selectedVersion.Texts).IsEquivalentTo([reason]);
        }
    }

    [Test]
    public async Task Sessions_VersionWithoutResponse_ListsOtherVersionAfterTimeLimit(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        var openVersion = TestRegistry.CreateVersion();
        var silentVersion = TestRegistry.CreateVersion();
        var session = new OpenSession { ProcessId = 100, RevitVersion = openVersion, Documents = [] };
        await using var silentBackground = new FakeBackground(silentVersion, new TestSessionRegistry(static () => new TaskCompletionSource<ListSessionsResult>().Task));
        await using var background = new FakeBackground(openVersion, new TestSessionRegistry(() => Task.FromResult(new ListSessionsResult { Sessions = [session] })));
        await using var agent = await TestAgent.ConnectAsync([openVersion, silentVersion], timeProvider, cancellationToken);

        // Act
        var call = agent.CallForTextsAsync("sessions", "{}", cancellationToken);
        await background.FirstClientDisconnected.WaitAsync(cancellationToken);
        await Polling.WaitUntilAsync(() =>
        {
            timeProvider.Advance(TimeSpan.FromSeconds(10));

            return call.IsCompleted;
        }, cancellationToken);

        // Assert
        var sessions = await call;
        await Assert.That(sessions.IsError).IsFalse();
        await Assert.That(sessions.Texts).IsEquivalentTo([$"{Header}\n100\t{openVersion}\t", $"Revit {silentVersion}: Revit took more than 10 seconds to respond. Repeat the command, or restart Revit."]);
    }

    [Test]
    public async Task GetSessions_SelectedVersion_DoesNotWaitForOtherVersion(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var silentVersion = TestRegistry.CreateVersion();
        await using var silentBackground = new FakeBackground(silentVersion, new TestSessionRegistry(static () => new TaskCompletionSource<ListSessionsResult>().Task));
        var connector = new RevitConnector(() => [silentVersion, registry.RevitVersion], new FakeTimeProvider());

        // Act
        var versions = await connector.GetSessionsAsync(registry.RevitVersion, cancellationToken);

        // Assert
        await Assert.That(versions.Select(static version => (version.RevitVersion, version.Sessions.Count))).IsEquivalentTo([(registry.RevitVersion, 1)]);
    }

    [Test]
    public async Task Connect_RevitWithoutResponse_FailsAfterTimeLimit(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        var session = new OpenSession { ProcessId = 100, RevitVersion = TestRegistry.CreateVersion(), Documents = [] };
        await using var background = new FakeBackground(session.RevitVersion, new TestSessionRegistry(() => Task.FromResult(new ListSessionsResult { Sessions = [session] })));
        var connector = new RevitConnector(() => [session.RevitVersion], timeProvider);

        // Act
        var connection = connector.ConnectAsync(session, cancellationToken);
        await Polling.WaitUntilAsync(() =>
        {
            timeProvider.Advance(TimeSpan.FromSeconds(10));

            return connection.IsCompleted;
        }, cancellationToken);

        // Assert
        await Assert.That(() => connection).Throws<CommandException>().WithMessage("Revit took more than 10 seconds to respond. Repeat the command, or restart Revit.");
    }

    [Test]
    [Arguments("session list")]
    [Arguments("session list --json id,revitVersion,documents")]
    [Arguments("find Brick --limit 5")]
    [Arguments("get 875267")]
    [Arguments("get 875267 --session 100")]
    [Arguments("get 875267 --session 999")]
    public async Task Run_ClosedOtherVersions_ChangeNoOutput(string commandLine, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var expectedResult = await TestRegistry.RunAsync([registry.RevitVersion], commandLine.Split(' '), cancellationToken);
        var result = await TestRegistry.RunAsync(["2027-closed", registry.RevitVersion, "2026-closed"], commandLine.Split(' '), cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(expectedResult);
    }

    [Test]
    public async Task Sessions_ClosedVersions_StartsNoBackgroundProcess(CancellationToken cancellationToken)
    {
        // Arrange
        string[] versions = [TestRegistry.CreateVersion(), TestRegistry.CreateVersion()];

        // Act
        var result = await TestRegistry.RunAsync(versions, ["session", "list"], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, Output: string.Empty, $"Revit is closed. Open Revit and repeat the command.{Environment.NewLine}"));
        await Assert.That(versions.Where(static version => BackgroundInstance.Exists(BackgroundPipeName.Create(version)))).IsEmpty();
    }
}

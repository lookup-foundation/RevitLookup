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
using RevitLookup.Launcher.Routing;
using TUnit.Assertions.Enums;

namespace RevitLookup.Cli.Tests.Launcher;

internal sealed class CommandRouterTests
{
    private const string DamagedMessage = "The program of RevitLookup for Revit 2027 failed to start. Repair or uninstall it in the installed apps of Windows.";

    private readonly TestPrograms _programs = new();
    private readonly TestTerminal _terminal = new();
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    public async Task Run_YearInSession_SelectsVersionWithoutRequests()
    {
        // Arrange
        _programs.Install("2024").Install("2025", 100).Install("2027", 200);

        // Act
        var exitCode = await RunAsync("find", "Brick", "--session", "2024");

        // Assert
        await Assert.That(_programs.Commands).IsEquivalentTo(["2024: find Brick --session 2024"]);
        await Assert.That(_programs.SessionRequests).IsEmpty();
        await Assert.That(exitCode).IsEqualTo(2024).Because("the launcher returns the exit code of the program");
    }

    [Test]
    public async Task Run_ProcessInSession_SelectsVersionOfProcess()
    {
        // Arrange
        _programs.Install("2025", 100, 104).Install("2027", 200);

        // Act
        await RunAsync("get", "850211", "-s", "104");

        // Assert
        await Assert.That(_programs.Commands).IsEquivalentTo(["2025: get 850211 -s 104"]);
    }

    [Test]
    [Arguments("find")]
    [Arguments("get")]
    [Arguments("set")]
    [Arguments("run")]
    [Arguments("mcp")]
    public async Task Run_OneOpenVersion_SelectsIt(string command)
    {
        // Arrange
        _programs.Install("2024").Install("2025", 100, 104).Install("2027");

        // Act
        await RunAsync(command);

        // Assert
        await Assert.That(_programs.Commands).IsEquivalentTo([$"2025: {command}"]);
        await Assert.That(_terminal.Messages).IsEmpty();
    }

    [Test]
    [Arguments("find")]
    [Arguments("mcp")]
    public async Task Run_ClosedRevit_SelectsLatestVersion(string command)
    {
        // Arrange
        _programs.Install("2024").Install("2027").Install("2025");

        // Act
        await RunAsync(command);

        // Assert
        await Assert.That(_programs.Commands).IsEquivalentTo([$"2027: {command}"]);
    }

    [Test]
    public async Task Run_SeveralOpenVersions_PrintsTableAndRequestsSession()
    {
        // Arrange
        _programs.Install("2024", 100).Install("2027", 20000);

        // Act
        var exitCode = await RunAsync("set", "850211", "--parameter", "Mark=W-12");

        // Assert
        await Assert.That(_programs.Commands).IsEmpty();
        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(_terminal.Data).IsEmpty();
        await Assert.That(_terminal.Messages).IsEqualTo("""
            ID     REVIT  DOCUMENTS
            20000  2027   Tower 20000.rvt
            100    2024   Tower 100.rvt

            Several Revit sessions are open. Select one with '--session <id>'.

            """.ReplaceLineEndings());
    }

    [Test]
    public async Task Run_McpWithSeveralOpenVersions_SelectsLatestOpenVersion()
    {
        // Arrange
        _programs.Install("2024", 100).Install("2025", 200).Install("2027");

        // Act
        await RunAsync("mcp");

        // Assert
        await Assert.That(_programs.Commands).IsEquivalentTo(["2025: mcp"]);
        await Assert.That(_terminal.Data).IsEmpty();
    }

    [Test]
    public async Task Run_UnknownSession_PrintsOpenSessionsAndInstalledVersions()
    {
        // Arrange
        _programs.Install("2025", 100).Install("2027");

        // Act
        var exitCode = await RunAsync("find", "--session", "2024");

        // Assert
        await Assert.That(_programs.Commands).IsEmpty();
        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(_terminal.Messages).IsEqualTo("""
            ID   REVIT  DOCUMENTS
            100  2025   Tower 100.rvt

            The session '2024' is not found. Select an open session or an installed version: 2027, 2025.

            """.ReplaceLineEndings());
    }

    [Test]
    [Arguments("session list")]
    [Arguments("find Brick --json Name")]
    [Arguments("mcp")]
    public async Task Run_OneInstalledVersion_PassesCommandWithoutRequests(string command)
    {
        // Arrange
        _programs.Install("2027", 100);

        // Act
        await RunAsync(command.Split(' '));

        // Assert
        await Assert.That(_programs.Commands).IsEquivalentTo([$"2027: {command}"]);
        await Assert.That(_programs.SessionRequests).IsEmpty();
    }

    [Test]
    [Arguments("")]
    [Arguments("--help")]
    [Arguments("find --help")]
    [Arguments("session")]
    [Arguments("session list --json")]
    [Arguments("unknown")]
    public async Task Run_CommandWithoutRevit_SelectsLatestVersionWithoutRequests(string command)
    {
        // Arrange
        _programs.Install("2024", 100).Install("2027", 200);

        // Act
        await RunAsync(command.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        // Assert
        await Assert.That(_programs.Commands).IsEquivalentTo([$"2027: {command}"]);
        await Assert.That(_programs.SessionRequests).IsEmpty();
    }

    [Test]
    public async Task Run_SessionList_CombinesVersions()
    {
        // Arrange
        _programs.Install("2024", 100).Install("2025").Install("2027", 200);

        // Act
        var exitCode = await RunAsync("session", "list");

        // Assert
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(_terminal.Messages).IsEmpty();
        await Assert.That(_terminal.Data).IsEqualTo("""
            ID   REVIT  DOCUMENTS
            200  2027   Tower 200.rvt
            100  2024   Tower 100.rvt

            """.ReplaceLineEndings());
        await Assert.That(_programs.SessionRequests).IsEquivalentTo([
            "2027: session list --json id,revitVersion,documents",
            "2025: session list --json id,revitVersion,documents",
            "2024: session list --json id,revitVersion,documents"
        ]);
    }

    [Test]
    public async Task Run_SessionListAsJson_PrintsSelectedFields()
    {
        // Arrange
        _programs.Install("2024", 100).Install("2027", 200);

        // Act
        await RunAsync("session", "list", "--json", "documents,id");

        // Assert
        await Assert.That(_terminal.Data).IsEqualTo("""
            [
                { "documents": ["Tower 200.rvt"], "id": 200 },
                { "documents": ["Tower 100.rvt"], "id": 100 }
            ]

            """.ReplaceLineEndings());
    }

    [Test]
    public async Task Run_SessionListWithClosedRevit_PrintsEmptyListAndMessage()
    {
        // Arrange
        _programs.Install("2024").Install("2027");

        // Act
        var exitCode = await RunAsync("session", "list", "--json=id");

        // Assert
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(_terminal.Data).IsEqualTo($"[]{Environment.NewLine}");
        await Assert.That(_terminal.Messages).IsEqualTo($"Revit is closed. Open Revit and repeat the command.{Environment.NewLine}");
    }

    [Test]
    public async Task Run_SessionListWithDamagedVersion_PrintsOtherVersions()
    {
        // Arrange
        _programs.Install("2024", 100).InstallDamaged("2027");

        // Act
        var exitCode = await RunAsync("session", "list");

        // Assert
        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(_terminal.Data).Contains("Tower 100.rvt");
        await Assert.That(_terminal.Messages).IsEqualTo($"{DamagedMessage}{Environment.NewLine}");
    }

    [Test]
    [Arguments("find", 2)]
    [Arguments("--help", 0)]
    public async Task Run_DamagedLatestVersion_SelectsNextVersion(string command, int requestCount)
    {
        // Arrange
        _programs.Install("2024").Install("2025").InstallDamaged("2027");

        // Act
        await RunAsync(command);

        // Assert
        await Assert.That(_programs.Commands).IsEquivalentTo([$"2025: {command}"]);
        await Assert.That(_programs.SessionRequests).Count().IsEqualTo(requestCount);
        await Assert.That(_terminal.Messages).IsEqualTo($"{DamagedMessage}{Environment.NewLine}");
    }

    [Test]
    [Arguments("find --session 2027")]
    [Arguments("find")]
    [Arguments("--help")]
    [Arguments("session list")]
    public async Task Run_OnlyDamagedVersion_PrintsVersionAndNextStep(string command)
    {
        // Arrange
        _programs.InstallDamaged("2027");

        // Act
        var exitCode = await RunAsync(command.Split(' '));

        // Assert
        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(_terminal.Messages).IsEqualTo($"{DamagedMessage}{Environment.NewLine}");
    }

    [Test]
    public async Task Run_SessionListWithOnlyDamagedVersions_ReturnsFailure()
    {
        // Arrange
        _programs.InstallDamaged("2026").InstallDamaged("2027");

        // Act
        var exitCode = await RunAsync("session", "list");

        // Assert
        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(_terminal.Data).IsEmpty();
        await Assert.That(_terminal.Messages).IsEqualTo($"{DamagedMessage}{Environment.NewLine}{DamagedMessage.Replace("2027", "2026")}{Environment.NewLine}");
    }

    [Test]
    public async Task Run_UnreadableList_NamesVersion()
    {
        // Arrange
        _programs.Install("2024", 100).Install("2027", static _ => Task.FromResult("Unhandled exception."));

        // Act
        await RunAsync("find");

        // Assert
        await Assert.That(_programs.Commands).IsEquivalentTo(["2024: find"]);
        await Assert.That(_terminal.Messages).IsEqualTo($"The program of RevitLookup for Revit 2027 returned no list of sessions. Repair or uninstall it in the installed apps of Windows.{Environment.NewLine}");
    }

    [Test]
    public async Task Run_ProgramWithoutResponse_SelectsOtherVersionAfterTimeLimit()
    {
        // Arrange
        _programs.Install("2024", 100).Install("2027", static async cancellationToken =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return "[]";
        });

        // Act
        var command = RunAsync("find");
        _timeProvider.Advance(TimeSpan.FromSeconds(10));
        await command;

        // Assert
        await Assert.That(_programs.Commands).IsEquivalentTo(["2024: find"]);
        await Assert.That(_terminal.Messages).IsEqualTo($"The program of RevitLookup for Revit 2027 took more than 10 seconds to respond. Restart Revit 2027.{Environment.NewLine}");
    }

    [Test]
    [Arguments("session list")]
    [Arguments("--help")]
    [Arguments("mcp")]
    public async Task Run_NoInstalledVersion_PrintsNextStep(string command)
    {
        // Act
        var exitCode = await RunAsync(command.Split(' '));

        // Assert
        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(_terminal.Data).IsEmpty();
        await Assert.That(_terminal.Messages).IsEqualTo($"RevitLookup is not installed. Install it for your version of Revit: https://github.com/lookup-foundation/RevitLookup/releases{Environment.NewLine}");
    }

    private Task<int> RunAsync(params string[] arguments)
    {
        return new CommandRouter(_programs.Versions, _programs, _terminal, _timeProvider).RunAsync(arguments);
    }
}

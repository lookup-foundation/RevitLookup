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
using System.Runtime.InteropServices;
using System.Text.Json;
using RevitLookup.Launcher.Programs;
using RevitLookup.Launcher.Versions;
using TUnit.Core.Enums;

namespace RevitLookup.Cli.Tests.Launcher;

internal sealed class LauncherExecutableTests
{
    private const int InterruptSignal = 2;
    private const string InitializeMessage = """{ "jsonrpc": "2.0", "id": 1, "method": "initialize", "params": { "protocolVersion": "2025-11-25", "capabilities": {}, "clientInfo": { "name": "test", "version": "1.0" } } }""";

    [Test]
    public async Task Run_TwoOpenVersions_ListsAndSelectsBoth(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstTable = new TestTable();
        using var secondTable = new TestTable();
        await firstTable.OpenRevitAsync(processId: 100, cancellationToken);
        await secondTable.OpenRevitAsync(processId: 200, cancellationToken);
        string[] versions = [firstTable.RevitVersion, secondTable.RevitVersion, TestTable.CreateVersion()];
        var expectedWidth = await CliExecutable.RunAsync(firstTable.RevitVersion, ["get", "875267.Width", "--session", "100"], cancellationToken);

        // Act
        var list = await LauncherExecutable.RunAsync(versions, ["session", "list", "--json", "id,revitVersion"], cancellationToken);
        var firstWidth = await LauncherExecutable.RunAsync(versions, ["get", "875267.Width", "--session", "100"], cancellationToken);
        var secondWidth = await LauncherExecutable.RunAsync(versions, ["get", "875267.Width", "--session", secondTable.RevitVersion], cancellationToken);
        var width = await LauncherExecutable.RunAsync(versions, ["get", "875267.Width"], cancellationToken);

        // Assert
        using var document = JsonDocument.Parse(list.Output);
        var sessions = document.RootElement.EnumerateArray().Select(static session => (session.GetProperty("id").GetInt32(), session.GetProperty("revitVersion").GetString()!));

        using (Assert.Multiple())
        {
            await Assert.That(sessions).IsEquivalentTo([(100, firstTable.RevitVersion), (200, secondTable.RevitVersion)]);
            await Assert.That(expectedWidth.ExitCode).IsEqualTo(0);
            await Assert.That(firstWidth).IsEqualTo(expectedWidth);
            await Assert.That(secondWidth).IsEqualTo(expectedWidth);
            await Assert.That(width.ExitCode).IsEqualTo(1);
            await Assert.That(width.Error).Contains("Select one with '--session <id>'.");
        }
    }

    [Test]
    public async Task Run_UninstalledVersion_SelectsRemainingVersion(CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        await table.OpenRevitAsync(processId: 100, cancellationToken);
        var uninstalledVersion = TestTable.CreateVersion();

        // Act
        var before = await LauncherExecutable.RunAsync([table.RevitVersion, uninstalledVersion], ["get", "875267.Width"], cancellationToken);
        var after = await LauncherExecutable.RunAsync([table.RevitVersion], ["get", "875267.Width"], cancellationToken);
        var selected = await LauncherExecutable.RunAsync([table.RevitVersion], ["get", "875267.Width", "--session", uninstalledVersion], cancellationToken);

        // Assert
        await Assert.That(before.ExitCode).IsEqualTo(0);
        await Assert.That(after).IsEqualTo(before);
        await Assert.That(selected.ExitCode).IsEqualTo(1);
        await Assert.That(selected.Error).Contains($"The session '{uninstalledVersion}' is not found.");
    }

    [Test]
    [Arguments("session", "list")]
    [Arguments("session", "list", "--json", "documents,id")]
    [Arguments("session", "list", "--json", "name")]
    [Arguments("find", "Кирпич \"Ziegel\"", "--category", "C:\\folder with spaces\\")]
    [Arguments("find", "", "\\\"", "a\\\\b", "%PATH%", "^&|<>", "*")]
    [Arguments("get", "1")]
    public async Task Run_AnyCommand_HasResultOfProgram(string[] arguments, CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        await table.OpenRevitAsync(processId: 100, cancellationToken);
        await table.OpenRevitAsync(processId: 20000, cancellationToken);
        string[] command = arguments[0] == "session" ? arguments : [..arguments, "--session", "100"];

        // Act
        var program = await CliExecutable.RunAsync(table.RevitVersion, command, cancellationToken);
        var oneVersion = await LauncherExecutable.RunAsync([table.RevitVersion], command, cancellationToken);
        var severalVersions = await LauncherExecutable.RunAsync([table.RevitVersion, TestTable.CreateVersion()], command, cancellationToken);

        // Assert
        await Assert.That(oneVersion).IsEqualTo(program);
        await Assert.That(severalVersions).IsEqualTo(program);
    }

    [Test]
    public async Task Run_Mcp_PassesOnlyMessagesOfProtocol(CancellationToken cancellationToken)
    {
        // Arrange
        var startInfo = LauncherExecutable.CreateStartInfo([TestTable.CreateVersion(), TestTable.CreateVersion()], ["mcp"]);
        startInfo.RedirectStandardInput = true;
        using var process = Process.Start(startInfo)!;

        // Act
        await process.StandardInput.WriteLineAsync(InitializeMessage.AsMemory(), cancellationToken);
        await process.StandardInput.FlushAsync(cancellationToken);
        var response = await process.StandardOutput.ReadLineAsync(cancellationToken);
        process.StandardInput.Close();
        var rest = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        // Assert
        using var document = JsonDocument.Parse(response!);

        using (Assert.Multiple())
        {
            await Assert.That(document.RootElement.GetProperty("result").GetProperty("serverInfo").GetProperty("name").GetString()).IsEqualTo("revitlookup");
            await Assert.That(rest).IsEmpty();
            await Assert.That(await process.StandardError.ReadToEndAsync(cancellationToken)).IsEmpty();
            await Assert.That(process.ExitCode).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Run_KilledLauncher_EndsProgram(CancellationToken cancellationToken)
    {
        // Arrange
        var startInfo = LauncherExecutable.CreateStartInfo([TestTable.CreateVersion()], ["mcp"]);
        startInfo.RedirectStandardInput = true;
        using var process = Process.Start(startInfo)!;
        await process.StandardInput.WriteLineAsync(InitializeMessage.AsMemory(), cancellationToken);
        await process.StandardInput.FlushAsync(cancellationToken);
        await process.StandardOutput.ReadLineAsync(cancellationToken);

        // Act
        process.Kill();

        // Assert
        await Assert.That(await process.StandardOutput.ReadToEndAsync(cancellationToken)).IsEmpty().Because("the output of the launcher closes when the program ends, although the input is open");
    }

    [Test]
    [RunOn(OS.Linux)]
    public async Task Run_InterruptFromTerminal_WaitsForExitCodeOfProgram(CancellationToken cancellationToken)
    {
        // Arrange
        var version = TestTable.CreateVersion();
        var launcher = LauncherExecutable.CreateStartInfo([version], ["mcp"]);
        var program = LauncherExecutable.CreateStartInfo([version], ["mcp"]);
        program.FileName = CliExecutable.Path;
        program.Environment[ProgramRunner.VersionVariable] = version;

        // Act
        var launcherResult = await InterruptAsync(launcher, cancellationToken);
        var programResult = await InterruptAsync(program, cancellationToken);

        // Assert
        await Assert.That(launcherResult).IsEqualTo(programResult);
    }

    [Test]
    public async Task Run_NoInstalledVersion_ReturnsFailure(CancellationToken cancellationToken)
    {
        // Arrange
        var startInfo = LauncherExecutable.CreateStartInfo([], ["session", "list"]);
        startInfo.Environment[InstalledVersions.Variable] = Path.PathSeparator.ToString();

        // Act
        var result = await Process.RunAndCaptureTextAsync(startInfo, cancellationToken);

        // Assert
        await Assert.That(result.ExitStatus.ExitCode).IsEqualTo(1);
        await Assert.That(result.StandardOutput).IsEmpty();
        await Assert.That(result.StandardError).StartsWith("RevitLookup is not installed.");
    }

    /// <summary>
    ///     Starts a server in its own process group and sends the signal of Ctrl+C to the group, as a terminal does.
    /// </summary>
    private static async Task<CommandResult> InterruptAsync(ProcessStartInfo startInfo, CancellationToken cancellationToken)
    {
        startInfo.RedirectStandardInput = true;
        startInfo.StartDetached = true;
        using var process = Process.Start(startInfo)!;
        await process.StandardInput.WriteLineAsync(InitializeMessage.AsMemory(), cancellationToken);
        await process.StandardInput.FlushAsync(cancellationToken);
        await process.StandardOutput.ReadLineAsync(cancellationToken);

        SendSignal(-process.Id, InterruptSignal);
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        return new CommandResult(process.ExitCode, output, error);
    }

    [DllImport("libc", EntryPoint = "kill")]
    private static extern int SendSignal(int processId, int signal);
}

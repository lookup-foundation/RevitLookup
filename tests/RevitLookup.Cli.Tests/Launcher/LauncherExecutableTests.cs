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

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using TUnit.Core.Enums;

namespace RevitLookup.Cli.Tests.Launcher;

internal sealed class LauncherExecutableTests
{
    private const int InterruptSignal = 2;
    private const int MissingFileError = 2;
    private const string InitializeMessage = """{ "jsonrpc": "2.0", "id": 1, "method": "initialize", "params": { "protocolVersion": "2025-11-25", "capabilities": {}, "clientInfo": { "name": "test", "version": "1.0" } } }""";

    private static readonly string MissingPath = Path.Combine(AppContext.BaseDirectory, "RevitLookup.Cli.missing");

    [Test]
    [Arguments("--help")]
    [Arguments("session", "list", "--json", "name")]
    [Arguments("find", "Кирпич \"Ziegel\"", "--category", "C:\\folder with spaces\\")]
    [Arguments("find", "", "\\\"", "a\\\\b", "%PATH%", "^&|<>", "*")]
    [Arguments("get", "1")]
    [Arguments("get", "875267.Width")]
    public async Task Run_AnyCommand_HasResultOfLatestProgram(string[] arguments, CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        await table.OpenRevitAsync(processId: 100, cancellationToken);
        string[] command = arguments[0] is "find" or "get" ? [..arguments, "--session", table.RevitVersion] : arguments;

        // Act
        var program = await CliExecutable.RunAsync(command, cancellationToken);
        var launcher = await LauncherExecutable.RunAsync([CliExecutable.Path, MissingPath], command, cancellationToken);

        // Assert
        await Assert.That(launcher).IsEqualTo(program);
    }

    [Test]
    public async Task Run_DamagedLatestVersion_PrintsCauseAndStartsNextVersion(CancellationToken cancellationToken)
    {
        // Arrange
        var program = await CliExecutable.RunAsync(["get"], cancellationToken);

        // Act
        var launcher = await LauncherExecutable.RunAsync([MissingPath, CliExecutable.Path], ["get"], cancellationToken);

        // Assert
        await Assert.That(program.ExitCode).IsEqualTo(2);
        await Assert.That(launcher).IsEqualTo(program with { Error = $"{CreateDamagedMessage("2027")}{program.Error}" });
    }

    [Test]
    public async Task Run_OnlyDamagedVersions_PrintsCausesAndReturnsOne(CancellationToken cancellationToken)
    {
        // Act
        var result = await LauncherExecutable.RunAsync([MissingPath, MissingPath], ["session", "list"], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 1, Output: "", $"{CreateDamagedMessage("2027")}{CreateDamagedMessage("2026")}"));
    }

    [Test]
    public async Task Run_NoInstalledVersion_PrintsNextStepAndReturnsOne(CancellationToken cancellationToken)
    {
        // Act
        var result = await LauncherExecutable.RunAsync([], ["session", "list"], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 1, Output: "", $"RevitLookup is not installed. Install it for your version of Revit: https://github.com/lookup-foundation/RevitLookup/releases{Environment.NewLine}"));
    }

    [Test]
    [NotInParallel]
    public async Task Run_SessionList_ContainsOpenRevitOfEachVersion(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstTable = new TestTable();
        using var secondTable = new TestTable();
        await firstTable.OpenRevitAsync(processId: 100, cancellationToken);
        await secondTable.OpenRevitAsync(processId: 200, cancellationToken);

        // Act
        var result = await LauncherExecutable.RunAsync([CliExecutable.Path], ["session", "list", "--json", "id,revitVersion"], cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains($$"""{ "id": 100, "revitVersion": "{{firstTable.RevitVersion}}" }""").And.Contains($$"""{ "id": 200, "revitVersion": "{{secondTable.RevitVersion}}" }""");
    }

    [Test]
    public async Task Run_Mcp_PassesOnlyMessagesOfProtocol(CancellationToken cancellationToken)
    {
        // Arrange
        var startInfo = LauncherExecutable.CreateStartInfo([CliExecutable.Path], ["mcp"]);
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
        var startInfo = LauncherExecutable.CreateStartInfo([CliExecutable.Path], ["mcp"]);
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
        var launcher = LauncherExecutable.CreateStartInfo([CliExecutable.Path], ["mcp"]);
        var program = LauncherExecutable.CreateStartInfo([], ["mcp"]);
        program.FileName = CliExecutable.Path;

        // Act
        var launcherResult = await InterruptAsync(launcher, cancellationToken);
        var programResult = await InterruptAsync(program, cancellationToken);

        // Assert
        await Assert.That(launcherResult).IsEqualTo(programResult);
    }

    private static string CreateDamagedMessage(string version)
    {
        var cause = new Win32Exception(MissingFileError).Message.TrimEnd('.');

        return $"The program of RevitLookup for Revit {version} failed to start: {cause} ('{MissingPath}'). Repair or uninstall it in the installed apps of Windows.{Environment.NewLine}";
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

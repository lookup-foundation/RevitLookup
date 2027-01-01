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
using RevitLookup.Cli.Commands;
using RevitLookup.Cli.Sessions;
using RevitLookup.Cli.Tests.Mcp;
using RevitLookup.Cli.Tests.Scripts;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Testing.Timing;
using TUnit.Assertions.Enums;

namespace RevitLookup.Cli.Tests.Commands;

internal sealed class RunCommandTests
{
    private const string UndoneMessage = "The changes are undone. Run the script with '--commit' to change the model.";

    private const string WriteSource = """
                                       using RevitLookup.Playground.Revit.Model.Scripts;
                                       return EmulatedModel.SetParameter(875267, "Comments", args.Length > 0 ? args[0] : "Checked") ? 0 : 3;
                                       """;

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_ChangedParameterWithoutCommit_DoesNotChangeModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile(WriteSource);

        // Act
        var result = await registry.RunAsync(["run", script.Path], cancellationToken);
        var comments = await registry.RunAsync(["get", "875267.Parameters['Comments']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, Output: string.Empty, $"{UndoneMessage}{Environment.NewLine}"));
            await Assert.That(comments.Output).IsEqualTo($"null{Environment.NewLine}");
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_ArgumentWithSpacesAndCommit_ChangesModel(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile(WriteSource);

        // Act
        var result = await registry.RunAsync(["run", script.Path, "--commit", "--", "Level 1 \"east\"", "--commit"], cancellationToken);
        var comments = await registry.RunAsync(["get", "875267.Parameters['Comments']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, Output: string.Empty, Error: string.Empty));
            await Assert.That(comments.Output).IsEqualTo($"Level 1 \"east\"{Environment.NewLine}");
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_LongScript_IsReasonForFailureOfOtherCommands(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var clock = new FakeTimeProvider();
        await registry.OpenRevitAsync(processId: 100, cancellationToken, revitClock: clock);
        await using var agent = await TestAgent.ConnectAsync([registry.RevitVersion], TimeProvider.System, cancellationToken);
        using var script = new ScriptFile("""
                                          File.WriteAllText(args[0], "");
                                          while (!File.Exists(args[1])) Thread.Sleep(10);
                                          """);

        var startedPath = script.GetPath("started");
        var endPath = script.GetPath("end");
        var run = registry.RunAsync(["run", script.Path, "--", startedPath, endPath], cancellationToken);
        await Polling.WaitUntilAsync(() => File.Exists(startedPath) || run.IsCompleted, cancellationToken);

        // Act
        var command = registry.RunAsync(["get", "875267.Width"], cancellationToken);
        var call = agent.CallForTextsAsync("get", """{ "paths": ["875267.Width"] }""", cancellationToken);
        await Polling.WaitUntilAsync(() =>
        {
            clock.Advance(TimeSpan.FromSeconds(1));

            return command.IsCompleted && call.IsCompleted;
        }, cancellationToken);

        await File.WriteAllTextAsync(endPath, string.Empty, cancellationToken);

        // Assert
        const string message = "Revit did not process the request within its time limit. Wait for the end of the script and repeat the request.";

        using (Assert.Multiple())
        {
            await Assert.That(await command).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, $"{message}{Environment.NewLine}"));
            await Assert.That((await call).IsError).IsTrue();
            await Assert.That((await call).Texts).IsEquivalentTo([message]);
            await Assert.That((await run).ExitCode).IsEqualTo(0);
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_CompilationErrors_PrintsLinesAndRunsNothing(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""
                                          Console.WriteLine("Started");
                                          int width = "wide";
                                          Console.WriteLine(height);
                                          """);

        // Act
        var result = await registry.RunAsync(["run", script.Path], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, $"""
            {script.Path}(2,13): error CS0029: Cannot implicitly convert type 'string' to 'int'
            {script.Path}(3,19): error CS0103: The name 'height' does not exist in the current context

            """.ReplaceLineEndings()));
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_CompilationErrorInFileWithUmlauts_PrintsPath(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("Größe();", "Wände prüfen.cs");

        // Act
        var result = await CliExecutable.RunAsync(["run", script.Path, "--session", registry.RevitVersion], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, $"{script.Path}(1,1): error CS0103: The name 'Größe' does not exist in the current context{Environment.NewLine}"));
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_ChangedFile_RunsNewCode(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""Console.WriteLine("First");""");
        var firstResult = await registry.RunAsync(["run", script.Path], cancellationToken);
        script.Write("""Console.WriteLine("Second");""");

        // Act
        var result = await registry.RunAsync(["run", script.Path], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstResult).IsEqualTo(new CommandResult(ExitCode: 0, $"First{Environment.NewLine}", Error: string.Empty));
            await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, $"Second{Environment.NewLine}", Error: string.Empty));
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_ScriptWithExitCode_PrintsOutputAndReturnsCode(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""
                                          Console.WriteLine("Walls");
                                          Console.Error.WriteLine("No level");
                                          return 7;
                                          """);

        // Act
        var result = await registry.RunAsync(["run", script.Path], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 7, $"Walls{Environment.NewLine}", $"No level{Environment.NewLine}"));
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_RejectedOutputAndMessages_ReturnsCodeOfScript(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""
                                          Console.WriteLine("Walls");
                                          return 7;
                                          """);

        await using var file = new FullDiskWriter();

        // Act
        var exitCode = await CommandLine.RunAsync(["run", script.Path], new RevitConnector(() => [registry.RevitVersion], TimeProvider.System), file, file, TextWriter.Null, cancellationToken);

        // Assert
        await Assert.That(exitCode).IsEqualTo(7);
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_ExceptionOfScript_PrintsLineAndUndoesChanges(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""
                                          using RevitLookup.Playground.Revit.Model.Scripts;
                                          EmulatedModel.SetParameter(875267, "Comments", "Checked");
                                          throw new InvalidOperationException("No level");
                                          """);

        // Act
        var result = await registry.RunAsync(["run", script.Path, "--commit"], cancellationToken);
        var comments = await registry.RunAsync(["get", "875267.Parameters['Comments']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, $"""
                {script.Path}(3): System.InvalidOperationException: No level
                The changes are undone.

                """.ReplaceLineEndings()));

            await Assert.That(comments.Output).IsEqualTo($"null{Environment.NewLine}");
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_RejectedTransaction_PrintsMessageOfRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        revit.Addin.Revit.Settings = new EmulatorSettings { ShouldRejectTransactions = true };
        using var script = new ScriptFile(WriteSource);

        // Act
        var result = await registry.RunAsync(["run", script.Path, "--commit"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ExitCode).IsEqualTo(3);
            await Assert.That(result.Error).StartsWith("Revit rolled back the transaction: ");
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_DumpOfElement_PrintsOutputOfGet(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""
                                          using RevitLookup.Playground.Revit.Model.Scripts;
                                          var wall = EmulatedModel.GetElement(875267);
                                          wall.Dump("WallType.Name", "Width", "Parameters['Length']");
                                          wall.Dump();
                                          """);

        // Act
        var result = await registry.RunAsync(["run", script.Path], cancellationToken);
        var json = await registry.RunAsync(["get", "875267", "--json", "WallType.Name,Width,Parameters['Length']"], cancellationToken);
        var members = await registry.RunAsync(["get", "875267"], cancellationToken);

        // Assert
        var lines = result.Output[json.Output.Length..].Split(Environment.NewLine);
        var memberNames = members.Output.Split(Environment.NewLine).Select(static line => line.Split(' ')[0]).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(result.Output).StartsWith(json.Output);
            await Assert.That(lines[0]).StartsWith("MEMBER ");
            await Assert.That(lines[1..^1].Select(static line => line.Split(' ')[0])).IsEquivalentTo(memberNames[1..31], CollectionOrdering.Matching);
            await Assert.That(result.Error).StartsWith($"Showing 30 of {memberNames.Length - 2} members.");
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_DumpOfCollection_PrintsItemsAndCount(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""
                                          Enumerable.Range(1, 10_000).Dump();
                                          1.5.Dump();
                                          """);

        // Act
        var result = await registry.RunAsync(["run", script.Path], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, string.Concat(Enumerable.Range(1, 30).Select(static number => $"{number}{Environment.NewLine}")) + $"1.5{Environment.NewLine}", $"Showing 30 of 10,000 items.{Environment.NewLine}"));
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_ScriptWithPackage_LoadsPackage(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""
                                          #:package Humanizer.Core@2.14.1
                                          using Humanizer;
                                          Console.WriteLine("wall".ToQuantity(3));
                                          """);

        await script.WriteNuGetSettingsAsync(cancellationToken);

        // Act
        var result = await registry.RunAsync(["run", script.Path], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, $"3 walls{Environment.NewLine}", Error: string.Empty));
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_TwoScriptsAtOnce_SeparateOutputs(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""
                                          for (var index = 0; index < 100; index++)
                                          {
                                              Console.WriteLine(args[0]);
                                          }
                                          """);

        // Act
        var results = await Task.WhenAll(new[] { "first", "second" }.Select(name => registry.RunAsync(["run", script.Path, "--", name], cancellationToken)));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(results[0]).IsEqualTo(new CommandResult(ExitCode: 0, string.Concat(Enumerable.Repeat($"first{Environment.NewLine}", 100)), Error: string.Empty));
            await Assert.That(results[1]).IsEqualTo(new CommandResult(ExitCode: 0, string.Concat(Enumerable.Repeat($"second{Environment.NewLine}", 100)), Error: string.Empty));
        }
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_Terminal_PrintsFileNameBeforeOutput(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""Console.WriteLine("Started");""");
        await using var terminal = new StringWriter();

        // Act
        var exitCode = await CommandLine.RunAsync(["run", script.Path], new RevitConnector(() => [registry.RevitVersion], TimeProvider.System), terminal, terminal, terminal, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(exitCode).IsEqualTo(0);
            await Assert.That(terminal.ToString()).IsEqualTo($"Compiling {Path.GetFileName(script.Path)}…{Environment.NewLine}Started{Environment.NewLine}");
        }
    }

    [Test]
    public async Task Run_MissingFileInTerminal_PrintsOnlyError(CancellationToken cancellationToken)
    {
        // Arrange
        await using var terminal = new StringWriter();

        // Act
        await CommandLine.RunAsync(["run", "missing.cs"], new RevitConnector(static () => [], TimeProvider.System), terminal, terminal, terminal, cancellationToken);

        // Assert
        await Assert.That(terminal.ToString()).IsEqualTo($"The script 'missing.cs' is not found. Write the path of a C# file.{Environment.NewLine}");
    }

    [Test]
    [ParallelLimiter<ScriptBuildLimit>]
    public async Task Run_CanceledCommand_EndsScriptAndUndoesChanges(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""
                                          using RevitLookup.Playground.Revit.Model.Scripts;
                                          EmulatedModel.SetParameter(875267, "Comments", "Checked");
                                          while (true)
                                          {
                                              Console.WriteLine("Running");
                                          }
                                          """);

        await using var output = new WatchedWriter("Running");
        await using var error = new StringWriter();
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act
        var command = CommandLine.RunAsync(["run", script.Path, "--commit"], new RevitConnector(() => [registry.RevitVersion], TimeProvider.System), output, error, TextWriter.Null, cancellation.Token);
        await output.Printed.WaitAsync(cancellationToken);
        await cancellation.CancelAsync();
        var exitCode = await command;
        var comments = await registry.RunAsync(["get", "875267.Parameters['Comments']"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(exitCode).IsEqualTo(1);
            await Assert.That(error.ToString()).IsEqualTo($"The script is canceled. Revit undoes its changes when it ends.{Environment.NewLine}");
            await Assert.That(comments.Output).IsEqualTo($"null{Environment.NewLine}");
        }
    }

    [Test]
    public async Task Run_ComputerWithoutDotNet_PrintsInstallCommand(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""Console.WriteLine("Started");""");

        // Act
        var result = await CliExecutable.RunAsync(["run", script.Path, "--session", registry.RevitVersion], cancellationToken, searchPath: string.Empty);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, $"A script requires the .NET SDK 10 or later. Install it with 'winget install Microsoft.DotNet.SDK.10'.{Environment.NewLine}"));
    }

    [Test]
    public async Task Run_SdkOfGlobalJsonIsMissing_PrintsMessageOfDotNet(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        using var script = new ScriptFile("""Console.WriteLine("Started");""");
        await File.WriteAllTextAsync(script.GetPath("global.json"), """{ "sdk": { "version": "99.0.100" } }""", cancellationToken);

        // Act
        var result = await registry.RunAsync(["run", script.Path], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ExitCode).IsEqualTo(1);
            await Assert.That(result.Error).StartsWith($"A script requires the .NET SDK 10 or later. Install it with 'winget install Microsoft.DotNet.SDK.10'.{Environment.NewLine}");
            await Assert.That(result.Error).Contains("99.0.100").And.Contains(script.GetPath("global.json"));
        }
    }

    [Test]
    public async Task Run_RevitWithoutScripts_PrintsFirstVersion(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken, year: 2024);
        using var script = new ScriptFile("""Console.WriteLine("Started");""");

        // Act
        var result = await registry.RunAsync(["run", script.Path], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, $"A script requires Revit 2025 or later. The session is Revit 2024.{Environment.NewLine}"));
    }

    [Test]
    public async Task Run_WrongFile_PrintsNextAction(CancellationToken cancellationToken)
    {
        // Arrange
        using var project = new ScriptFile("<Project/>", "Walls.csproj");

        // Act
        var missingFile = await TestRegistry.RunAsync(["2027-closed"], ["run", "missing.cs"], cancellationToken);
        var projectFile = await TestRegistry.RunAsync(["2027-closed"], ["run", project.Path], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(missingFile).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, $"The script 'missing.cs' is not found. Write the path of a C# file.{Environment.NewLine}"));
            await Assert.That(projectFile).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, $"The script '{project.Path}' requires the extension '.cs'.{Environment.NewLine}"));
        }
    }
}

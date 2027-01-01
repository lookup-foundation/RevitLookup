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

using RevitLookup.Cli.Commands;
using RevitLookup.Cli.Sessions;

namespace RevitLookup.Cli.Tests.Commands;

internal sealed class CommandLineTests
{
    [Test]
    public async Task Run_WithoutCommand_PrintsHelp(CancellationToken cancellationToken)
    {
        // Act
        var result = await TestRegistry.RunAsync(["2027-closed"], [], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 0, """
            Read and change the model that is open in Revit

            USAGE
              revitlookup <command> [flags]

            COMMANDS
              find        Find elements in the open document
              get         Read members of elements by their IDs
              set         Change parameters of elements
              run         Run a C# script in Revit
              session     List the open Revit sessions
              mcp         Start the MCP server for an AI client

            FLAGS
              -s, --session <id>       Use this Revit session, for example 2027
              -d, --document <title>   Use this open document instead of the active one

            VERSION OF REVIT
              '--session' selects a Revit by its year or its ID.
              Without it, a command uses the only open Revit.
              If several are open, a command lists them and requires '--session'.

            """.ReplaceLineEndings(), Error: string.Empty));
    }

    [Test]
    [Arguments("find", "revitlookup find [text] [flags]")]
    [Arguments("get", "revitlookup get <path>... [flags]")]
    [Arguments("set", "revitlookup set <id>... [flags]")]
    [Arguments("run", "revitlookup run <file> [flags] [-- <arguments>...]")]
    [Arguments("session", "revitlookup session <command> [flags]")]
    public async Task Run_Help_PrintsUsage(string command, string expectedUsage, CancellationToken cancellationToken)
    {
        // Act
        var result = await TestRegistry.RunAsync(["2027-closed"], [command, "--help"], cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(0);
        await Assert.That(result.Output).Contains($"USAGE{Environment.NewLine}  {expectedUsage}{Environment.NewLine}");
    }

    [Test]
    [Arguments("open", "Unrecognized command or argument 'open'.")]
    [Arguments("get", "Required argument 'path' missing for command: 'get'.")]
    [Arguments("get 850211 --fields", "The flag '--fields' is unknown.")]
    [Arguments("find --categry Walls", "The flag '--categry' is unknown.")]
    [Arguments("find --where Length", "The condition 'Length' requires a parameter, a sign (= != > >= < <=), and a value")]
    [Arguments("find --limit 0", "The limit '0' is not valid.")]
    [Arguments("find --limit many", "The limit 'many' is not valid.")]
    [Arguments("set 850211", "Option '--parameter' is required.")]
    [Arguments("set 850211 --parameter Mark", "The parameter 'Mark' requires a name and a value")]
    [Arguments("set 850211 --parameter =W-12", "The parameter '=W-12' requires a name and a value")]
    [Arguments("run", "Required argument 'file' missing for command: 'run'.")]
    [Arguments("run check-walls.cs --level", "The flag '--level' is unknown. Write '--' before a text that begins with a minus.")]
    [Arguments("session list --json title", "The field 'title' is unknown. The fields are: id, revitVersion, documents.")]
    public async Task Run_WrongCommand_ReturnsTwo(string commandLine, string expectedError, CancellationToken cancellationToken)
    {
        // Act
        var result = await TestRegistry.RunAsync(["2027-closed"], commandLine.Split(' '), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ExitCode).IsEqualTo(2);
            await Assert.That(result.Output).IsEmpty();
            await Assert.That(result.Error).StartsWith(expectedError);
            await Assert.That(result.Error).Contains("--help' to see the syntax.");
        }
    }

    [Test]
    [Arguments("-5")]
    [Arguments("-- --fields")]
    public async Task Run_TextWithMinus_SearchesText(string text, CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await registry.RunAsync(["find", ..text.Split(' ')], cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(0);
    }

    [Test]
    public async Task Run_SessionOfVersion_SelectsRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var firstRegistry = new TestRegistry();
        using var secondRegistry = new TestRegistry();
        await firstRegistry.OpenRevitAsync(processId: 100, cancellationToken);
        await secondRegistry.OpenRevitAsync(processId: 200, cancellationToken);
        string[] versions = [firstRegistry.RevitVersion, secondRegistry.RevitVersion];

        // Act
        await TestRegistry.RunAsync(versions, ["set", "875267", "--parameter", "Mark=First", "--session", "100"], cancellationToken);
        await TestRegistry.RunAsync(versions, ["set", "875267", "--parameter", "Mark=Second", "-s", secondRegistry.RevitVersion], cancellationToken);
        var firstMark = await TestRegistry.RunAsync(versions, ["get", "875267.Parameters['Mark']", $"--session={firstRegistry.RevitVersion}"], cancellationToken);
        var secondMark = await TestRegistry.RunAsync(versions, ["get", "875267.Parameters['Mark']", "-s200"], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstMark).IsEqualTo(new CommandResult(ExitCode: 0, $"First{Environment.NewLine}", Error: string.Empty));
            await Assert.That(secondMark).IsEqualTo(new CommandResult(ExitCode: 0, $"Second{Environment.NewLine}", Error: string.Empty));
        }
    }

    [Test]
    [Arguments("find Brick", "Several Revit sessions are open.")]
    [Arguments("get 875267", "Several Revit sessions are open.")]
    [Arguments("set 875267 --parameter Mark=W-1", "Several Revit sessions are open.")]
    [Arguments("find Brick --session 2024", "The session '2024' is closed.")]
    public async Task Run_NoUniqueSession_ListsSessionsAndReturnsOne(string commandLine, string expectedCause, CancellationToken cancellationToken)
    {
        // Arrange
        using var firstRegistry = new TestRegistry();
        using var secondRegistry = new TestRegistry();
        await firstRegistry.OpenRevitAsync(processId: 100, cancellationToken);
        await secondRegistry.OpenRevitAsync(processId: 200, cancellationToken);
        string[] versions = [secondRegistry.RevitVersion, firstRegistry.RevitVersion];

        // Act
        var list = await TestRegistry.RunAsync(versions, ["session", "list"], cancellationToken);
        var result = await TestRegistry.RunAsync(versions, commandLine.Split(' '), cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(1);
        await Assert.That(result.Output).IsEmpty();
        await Assert.That(result.Error).StartsWith($"{list.Output}{Environment.NewLine}{expectedCause} Select ").And.EndsWith($" with '--session <id>'.{Environment.NewLine}");
    }

    [Test]
    public async Task Run_YearWithoutOpenRevit_ListsOtherVersions(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        using var closedRegistry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var revit = await closedRegistry.OpenRevitAsync(processId: 200, cancellationToken);
        revit.Dispose();
        await TestRegistry.WaitForSessionsAsync(closedRegistry.RevitVersion, static sessions => sessions.Count == 0, cancellationToken);

        // Act
        var result = await TestRegistry.RunAsync([closedRegistry.RevitVersion, registry.RevitVersion], ["get", "875267", "--session", closedRegistry.RevitVersion], cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(1);
        await Assert.That(result.Error).Contains($"100  {registry.RevitVersion}").And.Contains($"The session '{closedRegistry.RevitVersion}' is closed.");
    }

    [Test]
    public async Task Run_ClosedRevit_ReturnsOne(CancellationToken cancellationToken)
    {
        // Act
        var result = await TestRegistry.RunAsync(["2027-closed"], ["get", "850211"], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 1, Output: string.Empty, $"Revit is closed. Open Revit and repeat the command.{Environment.NewLine}"));
    }

    [Test]
    public async Task Run_RejectedOutput_PrintsCause(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry();
        await registry.OpenRevitAsync(processId: 100, cancellationToken);
        await using var output = new FullDiskWriter();
        await using var error = new StringWriter();

        // Act
        var exitCode = await CommandLine.RunAsync(["get", "875267.Width"], new RevitConnector(() => [registry.RevitVersion], TimeProvider.System), output, error, TextWriter.Null, cancellationToken);

        // Assert
        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(error.ToString()).IsEqualTo($"Can't write the output. {FullDiskWriter.Message}{Environment.NewLine}");
    }
}

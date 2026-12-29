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

namespace RevitLookup.Cli.Tests.Commands;

internal sealed class CommandLineTests
{
    [Test]
    public async Task Run_WithoutCommand_PrintsHelp(CancellationToken cancellationToken)
    {
        // Act
        var result = await TestTable.RunAsync(revitVersion: null, [], cancellationToken);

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
              If several versions of Revit are open, only 'mcp' starts and uses the latest one.
              If Revit is closed, the latest installed version runs the command.

            """.ReplaceLineEndings(), Error: ""));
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
        var result = await TestTable.RunAsync(revitVersion: null, [command, "--help"], cancellationToken);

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
        var result = await TestTable.RunAsync("2027-closed", commandLine.Split(' '), cancellationToken);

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
        using var table = new TestTable();
        await table.OpenRevitAsync(processId: 100, cancellationToken);

        // Act
        var result = await table.RunAsync(["find", ..text.Split(' ')], cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(0);
    }

    [Test]
    public async Task Run_ClosedRevit_ReturnsOne(CancellationToken cancellationToken)
    {
        // Act
        var result = await TestTable.RunAsync("2027-closed", ["get", "850211"], cancellationToken);

        // Assert
        await Assert.That(result).IsEqualTo(new CommandResult(ExitCode: 1, Output: "", $"Revit 2027-closed is closed. Open Revit and repeat the command.{Environment.NewLine}"));
    }

    [Test]
    public async Task Run_MissingAddin_ReturnsOne(CancellationToken cancellationToken)
    {
        // Act
        var result = await TestTable.RunAsync(revitVersion: null, ["session", "list"], cancellationToken);

        // Assert
        await Assert.That(result.ExitCode).IsEqualTo(1);
        await Assert.That(result.Error).StartsWith("The folder of this program has no add-in.");
    }
}

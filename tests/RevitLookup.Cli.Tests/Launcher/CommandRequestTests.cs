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
using RevitLookup.Cli.Model;
using RevitLookup.Cli.Sessions;
using RevitLookup.Launcher.Routing;
using TUnit.Assertions.Enums;
using OpenSession = RevitLookup.Launcher.Sessions.OpenSession;

namespace RevitLookup.Cli.Tests.Launcher;

internal sealed class CommandRequestTests
{
    [Test]
    [Arguments("find", "--session", "2025")]
    [Arguments("find", "--session=2025")]
    [Arguments("find", "--session:2025")]
    [Arguments("find", "-s", "2025")]
    [Arguments("find", "-s=2025")]
    [Arguments("find", "-s:2025")]
    [Arguments("find", "-s2025")]
    [Arguments("find", "Brick", "--json", "Name", "--limit", "5", "-s", "2025")]
    [Arguments("find", "--json", "--session", "2025")]
    [Arguments("find", "Brick")]
    [Arguments("find", "Brick", "--document", "--session")]
    [Arguments("find", "--", "--session", "2025")]
    [Arguments("set", "850211", "--parameter", "Mark=-s2025")]
    [Arguments("run", "check-walls.cs", "--", "--session", "2025")]
    [Arguments("run", "check-walls.cs", "--session", "2025", "--", "--session", "2024")]
    public async Task Read_Session_EqualsSessionOfProgram(params string[] arguments)
    {
        // Arrange
        var program = CommandLine.CreateRootCommand(new RevitConnector(["2027"], TimeProvider.System)).Parse(arguments);

        // Act
        var request = CommandRequest.Read(arguments);

        // Assert
        await Assert.That(request.Session).IsEqualTo(program.GetValue<string?>("--session"));
    }

    [Test]
    public async Task Read_CommandsOfProgram_WithSessionRequireRevit()
    {
        // Arrange
        var commands = CommandLine.CreateRootCommand(new RevitConnector(["2027"], TimeProvider.System)).Subcommands;

        // Act
        var modelCommands = commands.Where(static command => CommandRequest.Read([command.Name]).Kind is CommandKind.Model);

        // Assert
        await Assert.That(modelCommands).IsEquivalentTo(commands.Where(static command => command.Options.Any(static option => option.Name == "--session")));
    }

    [Test]
    [Arguments("--help")]
    [Arguments("-h")]
    [Arguments("-?")]
    [Arguments("/h")]
    [Arguments("/?")]
    public async Task Read_Help_RequiresNoRevit(string option)
    {
        // Assert
        await Assert.That(CommandRequest.Read(["find", "--session", "2025", option])).IsEqualTo(new CommandRequest(CommandKind.Other));
        await Assert.That(CommandRequest.Read(["run", "check-walls.cs", "--", option]).Kind).IsEqualTo(CommandKind.Model);
    }

    [Test]
    [Arguments("--json", "id,documents")]
    [Arguments("--json=id,documents")]
    [Arguments("--json:id,documents")]
    [Arguments("--json", "id, documents")]
    public async Task Read_SessionListAsJson_HasFields(params string[] options)
    {
        // Act
        var request = CommandRequest.Read(["session", "list", ..options]);

        // Assert
        await Assert.That(request.Kind).IsEqualTo(CommandKind.SessionList);
        await Assert.That(request.Fields!).IsEquivalentTo(["id", "documents"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("--json")]
    [Arguments("--json", "name")]
    [Arguments("--json", "id", "documents")]
    [Arguments("--limit", "5")]
    public async Task Read_SessionListWithOtherOptions_RequiresNoRevit(params string[] options)
    {
        // Assert
        await Assert.That(CommandRequest.Read(["session", "list", ..options]).Kind).IsEqualTo(CommandKind.Other);
    }

    [Test]
    public async Task FieldNames_OpenSession_EqualFieldsOfProgram()
    {
        // Assert
        await Assert.That(OpenSession.FieldNames).IsEquivalentTo(SessionFields.Names);
    }
}

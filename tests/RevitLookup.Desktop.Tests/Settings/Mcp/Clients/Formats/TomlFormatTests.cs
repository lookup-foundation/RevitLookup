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

using RevitLookup.Desktop.Settings.Mcp.Clients;
using RevitLookup.Desktop.Settings.Mcp.Clients.Formats;

namespace RevitLookup.Desktop.Tests.Settings.Mcp.Clients.Formats;

internal sealed class TomlFormatTests
{
    private const string Table = "[mcp_servers.revitlookup]\ncommand = \"C:\\\\Кирпич\\\\RevitLookup.Cli.exe\"\nargs = [\"mcp\"]\n";

    private const string OtherTables = """
        # Кирпич and 🧱 in a comment
        [mcp_servers.files]
        command = 'C:\files.exe'
        args = [
          "-y", # yes
        ]

        # the projects
        [projects."C:/Tower"]
        trust_level = "trusted"
        """;

    private const string OtherContent = $"model = \"large\" # the model\n\n{OtherTables}";

    private static readonly ServerEntry Server = new(@"C:\Кирпич\RevitLookup.Cli.exe", ["mcp"]);

    [Test]
    [Arguments("", "")]
    [Arguments($"{OtherContent}\n", "\n")]
    [Arguments(OtherContent, "\n\n")]
    public async Task Write_FileWithoutServer_AddsTableAtEnd(string content, string separator)
    {
        // Act
        var text = new TomlFormat().Write(content, Server);

        // Assert
        await Assert.That(text).IsEqualTo($"{content}{separator}{Table}");
    }

    [Test]
    public async Task Write_WindowsLineEnds_PreservesLineEnds()
    {
        // Act
        var text = new TomlFormat().Write("model = \"large\"\r\n", Server);

        // Assert
        await Assert.That(text).IsEqualTo($"model = \"large\"\n\n{Table}".Replace("\n", "\r\n"));
    }

    [Test]
    public async Task Write_TableWithOtherPath_PreservesSettingsOfPerson()
    {
        // Arrange
        const string content = $"""
            [mcp_servers.revitlookup]
            default_tools_approval_mode = "prompt" # ask me
            args = ["mcp"] # one
            command = 'C:\Old\RevitLookup.Cli.exe' # the year 2026

            [mcp_servers.revitlookup.tools.set]
            approval_mode = "prompt"

            {OtherTables}
            """;

        // Act
        var text = new TomlFormat().Write(content, Server);

        // Assert
        await Assert.That(text).IsEqualTo(content.Replace(@"'C:\Old\RevitLookup.Cli.exe'", @"""C:\\Кирпич\\RevitLookup.Cli.exe"""));
    }

    [Test]
    public async Task Write_TableWithoutArguments_AddsArguments()
    {
        // Arrange
        const string content = $"[mcp_servers.revitlookup]\ncommand = \"old\" # path\n\n{OtherTables}";
        var format = new TomlFormat();

        // Act
        var text = format.Write(content, Server);

        // Assert
        await Assert.That(format.Read(text)!.IsSameServer(Server)).IsTrue();
        await Assert.That(text).EndsWith($"\n\n{OtherTables}");
    }

    [Test]
    [Arguments("[mcp_servers]\nrevitlookup = { command = \"old\" }\nother = { command = \"x\" }\n", "[mcp_servers]\nother = { command = \"x\" }\n")]
    [Arguments("mcp_servers.revitlookup.command = \"old\"\nmodel = \"large\"\n", "model = \"large\"\n")]
    [Arguments("model = \"large\"\n\n[mcp_servers.revitlookup]\nurl = \"http://localhost:1\"\n", "model = \"large\"\n")]
    [Arguments("model = \"large\"\n\n[mcp_servers.revitlookup.env]\nA = \"1\"\n", "model = \"large\"\n")]
    public async Task Write_EntryWithoutProgramInTable_ReplacesEntry(string content, string rest)
    {
        // Arrange
        var format = new TomlFormat();

        // Act
        var text = format.Write(content, Server);

        // Assert
        await Assert.That(format.Read(content)!.Command).IsNull();
        await Assert.That(text).IsEqualTo($"{rest}\n{Table}");
    }

    [Test]
    [Arguments("model = \"large\"\nservers = \n", "The settings file has an error in line 2. Correct the file and configure the client again.")]
    [Arguments("mcp_servers = { files = { command = \"x\" } }\n", "The settings file defines 'mcp_servers' in one line. Replace the line with a table for each server and configure the client again.")]
    public async Task Write_FileWithError_ThrowsMessageWithNextAction(string content, string message)
    {
        // Assert
        await Assert.That(() => new TomlFormat().Write(content, Server)).Throws<FormatException>().WithMessage(message);
    }

    [Test]
    [Arguments("[mcp_servers.\"revitlookup.files\"]\ncommand = \"npx\"\n")]
    [Arguments("[mcp_servers.revitlookup-files]\ncommand = \"npx\"\n")]
    public async Task Remove_ServerWithSimilarName_PreservesServer(string content)
    {
        // Arrange
        var format = new TomlFormat();

        // Act
        var text = format.Remove(content);

        // Assert
        await Assert.That(format.Read(content)).IsNull();
        await Assert.That(text).IsEqualTo(content);
    }

    [Test]
    public async Task Remove_TableBetweenTables_RemovesOnlyEntry()
    {
        // Arrange
        const string content = $"model = \"large\"\n\n{Table}\n[mcp_servers.revitlookup.env]\nA = \"1\"\n\n{OtherTables}";

        // Act
        var text = new TomlFormat().Remove(content);

        // Assert
        await Assert.That(text).IsEqualTo($"model = \"large\"\n\n{OtherTables}");
    }

    [Test]
    [Arguments("")]
    [Arguments($"{OtherContent}\n")]
    public async Task Remove_AddedTable_RestoresFile(string content)
    {
        // Arrange
        var format = new TomlFormat();

        // Act
        var text = format.Remove(format.Write(content, Server));

        // Assert
        await Assert.That(text).IsEqualTo(content);
    }
}

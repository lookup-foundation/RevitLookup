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
using System.Text.Json.Nodes;
using RevitLookup.Desktop.Settings.Mcp.Clients;
using RevitLookup.Desktop.Settings.Mcp.Clients.Formats;

namespace RevitLookup.Desktop.Tests.Settings.Mcp.Clients.Formats;

internal sealed class JsonFormatTests
{
    private static readonly ServerEntry Server = new(@"C:\Кирпич\RevitLookup.Cli.exe", ["mcp"]);

    [Test]
    public async Task Write_EmptyText_CreatesFile()
    {
        // Arrange
        var format = new JsonFormat { HasType = true, HasTools = true };

        // Act
        var text = format.Write("", Server);

        // Assert
        await Assert.That(text).IsEqualTo("""
            {
              "mcpServers": {
                "revitlookup": {
                  "type": "stdio",
                  "command": "C:\\Кирпич\\RevitLookup.Cli.exe",
                  "args": [
                    "mcp"
                  ],
                  "tools": [
                    "*"
                  ]
                }
              }
            }

            """.ReplaceLineEndings("\n"));
    }

    [Test]
    public async Task Write_CommentsAndTrailingCommas_ChangesOnlyEntry()
    {
        // Arrange
        const string content = """
            {
                // Кирпич, "}", and 🧱 in a comment
                "theme": "dark", /* a block with a , */
                "mcpServers": {
                    "files": { "command": "npx", "args": ["-y", "files"], }, // the files, of the project
                    /* "old": {}, */
                },
                "projects": { "C:/Tower": { "tools": [] } }, // last
            }
            """;

        // Act
        var text = new JsonFormat().Write(content, Server);

        // Assert
        await Assert.That(text).IsEqualTo("""
            {
                // Кирпич, "}", and 🧱 in a comment
                "theme": "dark", /* a block with a , */
                "mcpServers": {
                    "files": { "command": "npx", "args": ["-y", "files"], }, // the files, of the project
                    /* "old": {}, */
                    "revitlookup": {
                        "command": "C:\\Кирпич\\RevitLookup.Cli.exe",
                        "args": [
                            "mcp"
                        ]
                    },
                },
                "projects": { "C:/Tower": { "tools": [] } }, // last
            }
            """);
    }

    [Test]
    public async Task Write_CommentAfterLastServer_AddsCommaBeforeComment()
    {
        // Arrange
        const string content = "{\r\n\t\"mcpServers\": {\r\n\t\t\"files\": {} // the last one\r\n\t}\r\n}";

        // Act
        var text = new JsonFormat().Write(content, Server);

        // Assert
        await Assert.That(text).StartsWith("{\r\n\t\"mcpServers\": {\r\n\t\t\"files\": {}, // the last one\r\n\t\t\"revitlookup\": {\r\n\t\t\t\"command\": ").And.EndsWith("\r\n\t\t}\r\n\t}\r\n}");
    }

    [Test]
    [Arguments("{}")]
    [Arguments("""{"mcpServers":{}}""")]
    [Arguments("""{"theme":"dark"}""")]
    [Arguments("""{"mcpServers":{"files":{}},"theme":"dark"}""")]
    [Arguments("""{ "nested": { "mcpServers": { "revitlookup": { "command": "x" } } }, "mcpServers": { "files": {}, /* , */ } }""")]
    [Arguments("{ // comment\n}")]
    [Arguments("{\n  \"theme\": \"a // , } \\\" b\"\n}\n")]
    [Arguments("\n\n{ \"mcpServers\": {\n } }\n\n")]
    public async Task Write_ValidFile_AddsReadableEntryAndPreservesRest(string content)
    {
        // Arrange
        var format = new JsonFormat();
        var expectedNode = Parse(content);
        expectedNode["mcpServers"] ??= new JsonObject();

        // Act
        var text = format.Write(content, Server);
        var restoredText = format.Remove(text);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(format.Read(text)!.IsSameServer(Server)).IsTrue();
            await Assert.That(JsonNode.DeepEquals(Parse(restoredText), expectedNode)).IsTrue().Because(restoredText);
        }
    }

    [Test]
    public async Task Write_EntryWithOtherPath_PreservesSettingsOfPerson()
    {
        // Arrange
        const string content = """
            {
              "mcpServers": {
                "revitlookup": {
                  "command": "C:\\Old\\RevitLookup.Cli.exe", // the year 2026
                  "args": ["mcp"],
                  "env": { "ProductFolder__Name": "Test" },
                  "tools": ["find", "get"]
                },
                "files": {}
              }
            }
            """;

        // Act
        var text = new JsonFormat { HasTools = true }.Write(content, Server);

        // Assert
        await Assert.That(text).IsEqualTo(content.Replace(@"C:\\Old\\", @"C:\\Кирпич\\").Replace("""["mcp"]""", """
            [
                    "mcp"
                  ]
            """));
    }

    [Test]
    [Arguments("""{ "url": "http://localhost:1" }""")]
    [Arguments("""{ "command": 5 }""")]
    [Arguments("null")]
    public async Task Write_EntryWithoutProgram_ReplacesEntry(string entry)
    {
        // Arrange
        var format = new JsonFormat();
        var content = $$"""{ "mcpServers": { "revitlookup": {{entry}}, "files": {} } }""";

        // Act
        var text = format.Write(content, Server);

        // Assert
        await Assert.That(format.Read(content)!.Command).IsNull();
        await Assert.That(format.Read(text)!.IsSameServer(Server)).IsTrue();
        await Assert.That(text).EndsWith("""}, "files": {} } }""").And.DoesNotContain("url");
    }

    [Test]
    public async Task Write_SameServer_ReturnsSameText()
    {
        // Arrange
        const string content = """{ "mcpServers": { "revitlookup": { "args": ["mcp"], "command": "c:\\кирпич\\revitlookup.cli.exe" } } }""";

        // Act
        var text = new JsonFormat().Write(content, Server);

        // Assert
        await Assert.That(text).IsEqualTo(content);
    }

    [Test]
    [Arguments("{\n  \"theme\": \"dark\",\n  \"mcpServers\": [\n}", "The settings file has an error in line 4. Correct the file and configure the client again.")]
    [Arguments("[]", "The settings file requires an object at its root. Correct the file and configure the client again.")]
    [Arguments("""{ "mcpServers": [] }""", "The property 'mcpServers' of the settings file requires an object. Correct the file and configure the client again.")]
    public async Task Write_FileWithError_ThrowsMessageWithNextAction(string content, string message)
    {
        // Arrange
        var format = new JsonFormat();

        // Assert
        await Assert.That(() => format.Write(content, Server)).Throws<FormatException>().WithMessage(message);
        await Assert.That(() => format.Read(content)).Throws<FormatException>().WithMessage(message);
        await Assert.That(() => format.Remove(content)).Throws<FormatException>().WithMessage(message);
    }

    [Test]
    [Arguments("{\n  \"mcpServers\": {\n    \"revitlookup\": {}\n  }\n}", "{\n  \"mcpServers\": {}\n}")]
    [Arguments("{\n  \"mcpServers\": {\n    \"a\": {}, // a\n    \"revitlookup\": {\n    }\n  }\n}", "{\n  \"mcpServers\": {\n    \"a\": {} // a\n  }\n}")]
    [Arguments("{\r\n  \"mcpServers\": {\r\n    // ours\r\n    \"revitlookup\": {},\r\n    \"b\": {}\r\n  }\r\n}", "{\r\n  \"mcpServers\": {\r\n    // ours\r\n    \"b\": {}\r\n  }\r\n}")]
    [Arguments("""{ "mcpServers": { "a": 1, "revitlookup": {}, "b": 2 } }""", """{ "mcpServers": { "a": 1,  "b": 2 } }""")]
    [Arguments("""{ "mcpServers": { "a": 1 } }""", """{ "mcpServers": { "a": 1 } }""")]
    [Arguments("", "")]
    public async Task Remove_File_RemovesOnlyEntry(string content, string expectedText)
    {
        // Act
        var text = new JsonFormat().Remove(content);

        // Assert
        await Assert.That(text).IsEqualTo(expectedText);
    }

    private static JsonNode Parse(string text)
    {
        return JsonNode.Parse(text, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!;
    }
}

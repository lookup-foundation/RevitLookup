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

using RevitLookup.Contracts.Mcp;

namespace RevitLookup.Contracts.Tests.Mcp;

internal sealed class McpServerSettingsTests
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.");

    private string SettingsPath => Path.Combine(_folder.FullName, McpServerSettings.FileName);

    [After(Test)]
    public void DeleteFolder()
    {
        _folder.Delete(recursive: true);
    }

    [Test]
    [Arguments("{}")]
    [Arguments("""{ "disabledTools": null }""")]
    [Arguments("""{ "disabledTools": [] }""")]
    public async Task Read_NoDisabledTool_ReturnsEmptyList(string content, CancellationToken cancellationToken)
    {
        // Arrange
        await File.WriteAllTextAsync(SettingsPath, content, cancellationToken);

        // Act
        var settings = McpServerSettings.Read(SettingsPath);

        // Assert
        await Assert.That(settings.DisabledTools).IsEmpty();
    }

    [Test]
    [Arguments("Missing")]
    [Arguments("")]
    public async Task Read_MissingFileOrFolder_ReturnsEmptyList(string folderName)
    {
        // Act
        var settings = McpServerSettings.Read(Path.Combine(_folder.FullName, folderName, McpServerSettings.FileName));

        // Assert
        await Assert.That(settings.DisabledTools).IsEmpty();
    }

    [Test]
    [Arguments("")]
    [Arguments("null")]
    [Arguments("[]")]
    [Arguments("""{ "disabledTools": "find" }""")]
    [Arguments("""{ "disabledTools": ["find"], "disabledTools": [] }""")]
    public async Task Read_DamagedFile_DisablesToolsThatChangeModel(string content, CancellationToken cancellationToken)
    {
        // Arrange
        await File.WriteAllTextAsync(SettingsPath, content, cancellationToken);

        // Act
        var settings = McpServerSettings.Read(SettingsPath);

        // Assert
        await Assert.That(settings.DisabledTools).IsEquivalentTo(["set", "run"]);
    }

    [Test]
    public async Task Read_UnavailableFile_DisablesToolsThatChangeModel()
    {
        // Arrange
        Directory.CreateDirectory(SettingsPath);

        // Act
        var settings = McpServerSettings.Read(SettingsPath);

        // Assert
        await Assert.That(settings.DisabledTools).IsEquivalentTo(["set", "run"]);
    }
}

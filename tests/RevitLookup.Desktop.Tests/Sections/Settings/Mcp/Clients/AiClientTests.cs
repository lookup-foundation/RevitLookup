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

using RevitLookup.Desktop.Sections.Settings.Mcp.Clients;

namespace RevitLookup.Desktop.Tests.Sections.Settings.Mcp.Clients;

internal sealed class AiClientTests : IDisposable
{
    private readonly IReadOnlyList<AiClient> _clients;
    private readonly string _path = Path.Combine(Path.GetTempPath(), "RevitLookup.Desktop.Tests", Guid.NewGuid().ToString("N"));

    public AiClientTests()
    {
        _clients = AiClient.CreateAll(AiClientFolders.Create(Path.Combine(_path, "Profile"), Path.Combine(_path, "Roaming"), Path.Combine(_path, "Local")));
    }

    [Test]
    [Arguments("Profile/.claude.json", "Claude Code")]
    [Arguments("Roaming/Claude/", "Claude Desktop")]
    [Arguments("Profile/.codex/", "Codex")]
    [Arguments("Profile/.cursor/", "Cursor")]
    [Arguments("Profile/.gemini/settings.json", "Gemini CLI")]
    [Arguments("Local/github-copilot/intellij/", "GitHub Copilot in JetBrains IDEs")]
    [Arguments("Profile/.gemini/config/", "Google Antigravity")]
    [Arguments("Profile/.gemini/antigravity-ide/", "Google Antigravity")]
    [Arguments("Profile/.gemini/antigravity-cli/", "Google Antigravity")]
    [Arguments("Profile/.jetbrains/", "JetBrains Air")]
    [Arguments("Profile/.junie/", "Junie")]
    [Arguments("Profile/.kiro/", "Kiro")]
    [Arguments("Local/Microsoft/VisualStudio/17.0_1a2b3c4d/", "Visual Studio")]
    [Arguments("Local/Microsoft/VisualStudio/18.0_b653d53f/", "Visual Studio")]
    [Arguments("Roaming/Code/User/", "Visual Studio Code and GitHub Copilot CLI")]
    [Arguments("Profile/.copilot/", "Visual Studio Code and GitHub Copilot CLI")]
    public async Task IsInstalled_DataOfClient_FindsOnlyThisClient(string path, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        var installationPath = Path.Combine(_path, path);
        Directory.CreateDirectory(Path.GetDirectoryName(installationPath)!);
        if (!Path.EndsInDirectorySeparator(installationPath))
        {
            await File.WriteAllTextAsync(installationPath, "{}", cancellationToken);
        }

        // Act
        var names = _clients.Where(static client => client.IsInstalled).Select(static client => client.Name);

        // Assert
        await Assert.That(names).IsEquivalentTo([expectedName]);
    }

    [Test]
    [Arguments("Profile/.gemini/")]
    [Arguments("Local/Microsoft/VisualStudio/16.0_1a2b3c4d/")]
    [Arguments("Local/Microsoft/VisualStudio/Packages/")]
    [Arguments("Local/github-copilot/")]
    public async Task IsInstalled_DataOfOtherPrograms_FindsNoClient(string path)
    {
        // Arrange
        Directory.CreateDirectory(Path.Combine(_path, path));

        // Assert
        await Assert.That(_clients.Where(static client => client.IsInstalled)).IsEmpty();
    }

    [Test]
    public async Task CreateAll_Clients_HaveOrderOfNamesAndSeparateFiles()
    {
        // Assert
        await Assert.That(_clients.Select(static client => client.Name)).IsInOrder();
        await Assert.That(_clients.Select(static client => client.SettingsPath)).HasDistinctItems();
    }

    public void Dispose()
    {
        if (Directory.Exists(_path))
        {
            Directory.Delete(_path, recursive: true);
        }
    }
}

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

using System.Runtime.Versioning;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Desktop.CommandLine;
using RevitLookup.Desktop.Sections.Settings.Mcp.Clients;
using TUnit.Core.Enums;

namespace RevitLookup.Desktop.Tests.Sections.Settings.Mcp.Clients;

internal sealed class AiClientSettingsTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "RevitLookup.Desktop.Tests", Guid.NewGuid().ToString("N"));
    private readonly AiClientSettings _settings;

    public AiClientSettingsTests()
    {
        _settings = new AiClientSettings(AiClientFolders.Create(Path.Combine(_path, "Profile"), Path.Combine(_path, "Roaming"), Path.Combine(_path, "Local")), new LauncherFolders([Path.Combine(_path, "Launcher")]), new TerminalFolders(() => [_path]), NullLogger<AiClientSettings>.Instance);
    }

    private string ProgramPath => Path.Combine(_path, OperatingSystem.IsWindows() ? "revitlookup.exe" : "revitlookup");

    private string LauncherPath => Path.Combine(_path, "Launcher", OperatingSystem.IsWindows() ? "revitlookup.exe" : "revitlookup");

    [Test]
    [Arguments("Claude Code", "Profile/.claude.json")]
    [Arguments("Claude Desktop", "Roaming/Claude/claude_desktop_config.json")]
    [Arguments("Codex", "Profile/.codex/config.toml")]
    [Arguments("Cursor", "Profile/.cursor/mcp.json")]
    [Arguments("Gemini CLI", "Profile/.gemini/settings.json")]
    [Arguments("GitHub Copilot in JetBrains IDEs", "Local/github-copilot/intellij/mcp.json", "servers")]
    [Arguments("Google Antigravity", "Profile/.gemini/config/mcp_config.json")]
    [Arguments("JetBrains Air", "Profile/.jetbrains/mcp/mcp.json")]
    [Arguments("Junie", "Profile/.junie/mcp/mcp.json")]
    [Arguments("Kiro", "Profile/.kiro/settings/mcp.json")]
    [Arguments("Visual Studio", "Profile/.mcp.json", "servers")]
    [Arguments("Visual Studio Code and GitHub Copilot CLI", "Profile/.copilot/mcp-config.json")]
    public async Task Configure_ForeignContent_ChangesOnlyEntry(string name, string path, string serversProperty = "mcpServers", CancellationToken cancellationToken = default)
    {
        // Arrange
        var client = _settings.Clients.Single(client => client.Name == name);
        var settingsPath = Path.Combine(_path, path);
        var content = path.EndsWith(".toml", StringComparison.Ordinal)
            ? "# the servers\n[mcp_servers.files]\ncommand = \"npx\"\n"
            : $"{{\n  // the servers\n  \"{serversProperty}\": {{\n    \"files\": {{ \"command\": \"npx\" }}\n  }},\n  \"theme\": \"dark\"\n}}\n";

        Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
        await File.WriteAllTextAsync(settingsPath, content, cancellationToken);
        var stateBefore = _settings.Read(client);

        // Act
        _settings.Configure(client);

        // Assert
        var configuredState = _settings.Read(client);
        var configuredText = await File.ReadAllTextAsync(settingsPath, cancellationToken);
        _settings.Remove(client);
        using (Assert.Multiple())
        {
            await Assert.That(client.SettingsPath).IsEqualTo(Path.GetFullPath(settingsPath));
            await Assert.That(stateBefore).IsEqualTo(AiClientState.NotConfigured);
            await Assert.That(configuredState).IsEqualTo(AiClientState.Configured);
            await Assert.That(configuredText.StartsWith(content[..content.IndexOf("npx", StringComparison.Ordinal)], StringComparison.Ordinal)).IsTrue().Because(configuredText);
            await Assert.That(await File.ReadAllTextAsync(settingsPath, cancellationToken)).IsEqualTo(content);
            await Assert.That(Directory.GetFiles(Path.GetDirectoryName(settingsPath)!)).HasSingleItem().Because("the temporary file is removed");
        }
    }

    [Test]
    public async Task Configure_MissingFile_CreatesFile()
    {
        foreach (var client in _settings.Clients)
        {
            // Act
            _settings.Configure(client);

            // Assert
            await Assert.That(_settings.Read(client)).IsEqualTo(AiClientState.Configured).Because(client.Name);
        }
    }

    [Test]
    [MatrixDataSource]
    public async Task Configure_Command_DependsOnlyOnLauncher([Matrix(true, false)] bool isInstalled, [Matrix(true, false)] bool isInPath, CancellationToken cancellationToken)
    {
        // Arrange
        var expectedEntry = isInstalled ? new ServerEntry(LauncherPath, ["mcp"]) : ServerEntry.Installed;
        if (isInstalled)
        {
            await CreateProgramAsync(LauncherPath, cancellationToken);
        }

        if (isInPath)
        {
            await CreateProgramAsync(ProgramPath, cancellationToken);
        }

        foreach (var client in _settings.Clients)
        {
            // Act
            _settings.Configure(client);

            // Assert
            var text = await File.ReadAllTextAsync(client.SettingsPath, cancellationToken);
            await Assert.That(text).IsEqualTo(client.Format.Write(string.Empty, expectedEntry)).Because(client.Name);
        }
    }

    [Test]
    public async Task Configure_ProgramOfOneVersion_ReplacesEntry(CancellationToken cancellationToken)
    {
        // Arrange
        await CreateProgramAsync(LauncherPath, cancellationToken);
        foreach (var client in _settings.Clients)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
            await File.WriteAllTextAsync(client.SettingsPath, client.Format.Write(string.Empty, ServerEntry.Installed), cancellationToken);
            var stateBefore = _settings.Read(client);

            // Act
            _settings.Configure(client);

            // Assert
            var text = await File.ReadAllTextAsync(client.SettingsPath, cancellationToken);
            await Assert.That(stateBefore).IsEqualTo(AiClientState.Outdated).Because(client.Name);
            await Assert.That(_settings.Read(client)).IsEqualTo(AiClientState.Configured).Because(client.Name);
            await Assert.That(text).IsEqualTo(client.Format.Write(string.Empty, new ServerEntry(LauncherPath, ["mcp"]))).Because(client.Name);
        }
    }

    [Test]
    public async Task Read_EntryOfOtherFolder_ReturnsOutdated(CancellationToken cancellationToken)
    {
        // Arrange
        var client = _settings.Clients.Single(client => client.Name == "Cursor");
        Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
        await File.WriteAllTextAsync(client.SettingsPath, client.Format.Write(string.Empty, new ServerEntry("old", ["mcp"])), cancellationToken);

        // Act
        var state = _settings.Read(client);

        // Assert
        await Assert.That(state).IsEqualTo(AiClientState.Outdated);
    }

    [Test]
    public async Task Read_LauncherOfUninstalledVersion_ReturnsOutdated(CancellationToken cancellationToken)
    {
        // Arrange
        await CreateProgramAsync(LauncherPath, cancellationToken);
        var client = _settings.Clients.Single(client => client.Name == "Claude Desktop");
        _settings.Configure(client);
        var stateBefore = _settings.Read(client);

        // Act
        File.Delete(LauncherPath);

        // Assert
        await Assert.That(stateBefore).IsEqualTo(AiClientState.Configured);
        await Assert.That(_settings.Read(client)).IsEqualTo(AiClientState.Outdated);
    }

    [Test]
    [Arguments("revitlookup", true, AiClientState.Configured)]
    [Arguments("revitlookup.exe", true, AiClientState.Configured)]
    [Arguments("revitlookup", false, AiClientState.Outdated)]
    public async Task Read_CommandName_DependsOnPath(string command, bool isInPath, AiClientState expectedState, CancellationToken cancellationToken)
    {
        // Arrange
        var client = _settings.Clients.Single(client => client.Name == "Cursor");
        Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
        await File.WriteAllTextAsync(client.SettingsPath, client.Format.Write(string.Empty, new ServerEntry(command, ["mcp"])), cancellationToken);
        if (isInPath)
        {
            await CreateProgramAsync(ProgramPath, cancellationToken);
        }

        // Act
        var state = _settings.Read(client);

        // Assert
        await Assert.That(state).IsEqualTo(expectedState);
    }

    [Test]
    [Arguments(true, "mcp", AiClientState.Configured)]
    [Arguments(true, "find", AiClientState.Outdated)]
    [Arguments(false, "mcp", AiClientState.Outdated)]
    public async Task Read_CommandPath_DependsOnFileAndArguments(bool isInstalled, string argument, AiClientState expectedState, CancellationToken cancellationToken)
    {
        // Arrange
        var client = _settings.Clients.Single(client => client.Name == "Codex");
        Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
        await File.WriteAllTextAsync(client.SettingsPath, client.Format.Write(string.Empty, new ServerEntry(ProgramPath, [argument])), cancellationToken);
        if (isInstalled)
        {
            await CreateProgramAsync(ProgramPath, cancellationToken);
        }

        // Act
        var state = _settings.Read(client);

        // Assert
        await Assert.That(state).IsEqualTo(expectedState);
    }

    [Test]
    public async Task Configure_BrokenFile_ThrowsAndPreservesFile(CancellationToken cancellationToken)
    {
        // Arrange
        const string content = "{\n  \"servers\" = {\n";

        using (Assert.Multiple())
        {
            foreach (var client in _settings.Clients)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
                await File.WriteAllTextAsync(client.SettingsPath, content, cancellationToken);

                // Assert
                await Assert.That(() => _settings.Configure(client)).Throws<AiClientException>().WithMessageContaining("Can't read the settings file: error in line ").Because(client.Name);
                await Assert.That(() => _settings.Remove(client)).Throws<AiClientException>().Because(client.Name);
                await Assert.That(() => _settings.Read(client)).Throws<AiClientException>().Because(client.Name);
                await Assert.That(await File.ReadAllTextAsync(client.SettingsPath, cancellationToken)).IsEqualTo(content).Because(client.Name);
            }
        }
    }

    [Test]
    public async Task Configure_ByteOrderMark_PreservesMark(CancellationToken cancellationToken)
    {
        // Arrange
        var client = _settings.Clients.Single(client => client.Name == "Cursor");
        Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
        await File.WriteAllTextAsync(client.SettingsPath, "{}", Encoding.UTF8, cancellationToken);

        // Act
        _settings.Configure(client);

        // Assert
        var bytes = await File.ReadAllBytesAsync(client.SettingsPath, cancellationToken);
        await Assert.That(bytes.Take(4)).IsEquivalentTo([.. Encoding.UTF8.Preamble, (byte)'{']);
        await Assert.That(_settings.Read(client)).IsEqualTo(AiClientState.Configured);
    }

    [Test]
    public async Task Configure_OtherEncoding_ThrowsAndPreservesFile(CancellationToken cancellationToken)
    {
        // Arrange
        byte[] content = [.. "{ \"name\": \""u8, 0xCA, .. "\" }"u8];
        var client = _settings.Clients.Single(client => client.Name == "Cursor");
        Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
        await File.WriteAllBytesAsync(client.SettingsPath, content, cancellationToken);

        // Assert
        await Assert.That(() => _settings.Configure(client)).Throws<AiClientException>().WithMessage("Can't read the settings file: save it in the encoding UTF-8");
        await Assert.That(await File.ReadAllBytesAsync(client.SettingsPath, cancellationToken)).IsEquivalentTo(content);
    }

    [Test]
    public async Task Configure_ReadOnlyFile_ThrowsAndPreservesFile(CancellationToken cancellationToken)
    {
        // Arrange
        var client = _settings.Clients.Single(client => client.Name == "Cursor");
        Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
        await File.WriteAllTextAsync(client.SettingsPath, "{}", cancellationToken);
        var file = new FileInfo(client.SettingsPath) { IsReadOnly = true };

        // Assert
        await Assert.That(() => _settings.Configure(client)).Throws<AiClientException>().WithMessage("Can't open the settings file: it is read-only, or access is denied");
        await Assert.That(await File.ReadAllTextAsync(client.SettingsPath, cancellationToken)).IsEqualTo("{}");
        file.IsReadOnly = false;
    }

    [Test]
    public async Task Configure_OpenFile_ThrowsAndPreservesFile(CancellationToken cancellationToken)
    {
        // Arrange
        var client = _settings.Clients.Single(client => client.Name == "Cursor");
        Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
        await File.WriteAllTextAsync(client.SettingsPath, "{}", cancellationToken);

        // Act
        await using (new FileStream(client.SettingsPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            await Assert.That(() => _settings.Configure(client)).Throws<AiClientException>().WithMessageContaining("Can't open the settings file: ");
        }

        // Assert
        await Assert.That(await File.ReadAllTextAsync(client.SettingsPath, cancellationToken)).IsEqualTo("{}");
        await Assert.That(_settings.Read(client)).IsEqualTo(AiClientState.NotConfigured);
    }

    [Test]
    public async Task Configure_FileThatClientReads_ChangesFile(CancellationToken cancellationToken)
    {
        // Arrange
        var client = _settings.Clients.Single(client => client.Name == "Cursor");
        Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
        await File.WriteAllTextAsync(client.SettingsPath, "{}", cancellationToken);

        // Act
        await using (new FileStream(client.SettingsPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            _settings.Configure(client);
        }

        // Assert
        await Assert.That(_settings.Read(client)).IsEqualTo(AiClientState.Configured);
        await Assert.That(Directory.GetFiles(Path.GetDirectoryName(client.SettingsPath)!)).HasSingleItem().Because("the temporary file is removed");
    }

    [Test]
    [ExcludeOn(OS.Windows)]
    [UnsupportedOSPlatform("windows")]
    public async Task Configure_FolderRejectsNewFile_ThrowsAndPreservesFile(CancellationToken cancellationToken)
    {
        // Arrange
        var client = _settings.Clients.Single(client => client.Name == "Cursor");
        var folder = Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
        await File.WriteAllTextAsync(client.SettingsPath, "{}", cancellationToken);
        var mode = folder.UnixFileMode;
        folder.UnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserExecute;

        // Act
        await Assert.That(() => _settings.Configure(client)).Throws<AiClientException>().WithMessage("Can't open the settings file: it is read-only, or access is denied");
        folder.UnixFileMode = mode;

        // Assert
        await Assert.That(await File.ReadAllTextAsync(client.SettingsPath, cancellationToken)).IsEqualTo("{}").Because("a write without the temporary file can damage the settings");
    }

    [Test]
    [Arguments(unchecked((int)0x80070020), "Can't open the settings file: it is open in another program")]
    [Arguments(unchecked((int)0x80070021), "Can't open the settings file: it is open in another program")]
    [Arguments(unchecked((int)0x80070027), "Can't save the settings file: the disk is full")]
    [Arguments(unchecked((int)0x80070070), "Can't save the settings file: the disk is full")]
    [Arguments(unchecked((int)0x80070035), "Can't open the settings file: The network path was not found.")]
    public async Task DescribeFailure_ErrorOfWindows_StatesReason(int code, string expectedText)
    {
        // Assert
        await Assert.That(AiClientSettings.DescribeFailure(new IOException("The network path was not found.", code))).IsEqualTo(expectedText);
    }

    [Test]
    [ExcludeOn(OS.Windows)]
    [UnsupportedOSPlatform("windows")]
    public async Task Configure_SymbolicLink_ChangesTargetAndPreservesPermissions(CancellationToken cancellationToken)
    {
        // Arrange
        const UnixFileMode mode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        var client = _settings.Clients.Single(client => client.Name == "Claude Code");
        var targetPath = Path.Combine(_path, "target.json");
        Directory.CreateDirectory(Path.GetDirectoryName(client.SettingsPath)!);
        await File.WriteAllTextAsync(targetPath, "{}", cancellationToken);
        File.SetUnixFileMode(targetPath, mode);
        File.CreateSymbolicLink(client.SettingsPath, targetPath);

        // Act
        _settings.Configure(client);

        // Assert
        await Assert.That(new FileInfo(client.SettingsPath).LinkTarget).IsEqualTo(targetPath);
        await Assert.That(await File.ReadAllTextAsync(targetPath, cancellationToken)).Contains("revitlookup");
        await Assert.That(File.GetUnixFileMode(targetPath)).IsEqualTo(mode);
    }

    [Test]
    public async Task Create_ClaudeDesktopFromStore_UsesFolderOfPackage()
    {
        // Arrange
        var localPath = Path.Combine(_path, "Local");
        var packagePath = Path.Combine(localPath, "Packages", "Claude_pzs8sxrjxfjjc", "LocalCache", "Roaming", "Claude");
        Directory.CreateDirectory(packagePath);

        // Act
        var folders = AiClientFolders.Create(Path.Combine(_path, "Profile"), Path.Combine(_path, "Roaming"), localPath);

        // Assert
        await Assert.That(folders.ClaudeDesktop).IsEqualTo(packagePath);
    }

    public void Dispose()
    {
        if (Directory.Exists(_path))
        {
            Directory.Delete(_path, recursive: true);
        }
    }

    private static async Task CreateProgramAsync(string path, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, string.Empty, cancellationToken);
    }
}

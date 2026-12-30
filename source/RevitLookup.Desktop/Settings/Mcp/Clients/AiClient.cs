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

using RevitLookup.Desktop.Settings.Mcp.Clients.Formats;

namespace RevitLookup.Desktop.Settings.Mcp.Clients;

/// <summary>
///     Represents an application with an AI agent that can start an MCP server.
/// </summary>
internal sealed record AiClient
{
    /// <summary>
    ///     Gets or initializes the name of the application.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the path of the file with the MCP servers.
    /// </summary>
    public required string SettingsPath { get; init; }

    /// <summary>
    ///     Gets or initializes the paths of the files and the folders that the application creates on the computer.
    /// </summary>
    /// <remarks>A path with <c>*</c> at its end is the start of the name of a folder.</remarks>
    public required IReadOnlyList<string> InstallationPaths { get; init; }

    /// <summary>
    ///     Gets or initializes the format of the file with the MCP servers.
    /// </summary>
    public required IClientFormat Format { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the application reads a changed file only after a restart.
    /// </summary>
    /// <remarks>The value follows the documentation of the application.</remarks>
    public bool RequiresRestart { get; init; }

    /// <summary>
    ///     Gets a value indicating whether one of the <see cref="InstallationPaths" /> exists.
    /// </summary>
    public bool IsInstalled => InstallationPaths.Any(Exists);

    /// <summary>
    ///     Creates the supported clients.
    /// </summary>
    /// <param name="folders">The folders with the settings of the clients.</param>
    /// <returns>The clients in the order of their names.</returns>
    /// <remarks>
    ///     The documentation of each client describes its file:
    ///     <list type="bullet">
    ///         <item><description><see href="https://code.claude.com/docs/en/mcp">Claude Code</see></description></item>
    ///         <item><description><see href="https://modelcontextprotocol.io/docs/develop/connect-local-servers">Claude Desktop</see></description></item>
    ///         <item><description><see href="https://learn.chatgpt.com/docs/extend/mcp">Codex</see></description></item>
    ///         <item><description><see href="https://cursor.com/docs/context/mcp">Cursor</see></description></item>
    ///         <item><description><see href="https://geminicli.com/docs/tools/mcp-server">Gemini CLI</see></description></item>
    ///         <item><description><see href="https://github.com/microsoft/copilot-intellij-feedback/issues/2044">GitHub Copilot in JetBrains IDEs</see></description></item>
    ///         <item><description><see href="https://antigravity.google/docs/mcp">Google Antigravity</see></description></item>
    ///         <item><description><see href="https://www.jetbrains.com/help/air/air-in-ides-extend-agent-capabilities.html">JetBrains Air</see></description></item>
    ///         <item><description><see href="https://junie.jetbrains.com/docs/junie-cli-mcp-configuration.html">Junie</see></description></item>
    ///         <item><description><see href="https://kiro.dev/docs/mcp/configuration/">Kiro</see></description></item>
    ///         <item><description><see href="https://learn.microsoft.com/en-us/visualstudio/ide/mcp-servers">Visual Studio</see></description></item>
    ///         <item><description><see href="https://code.visualstudio.com/docs/agents/reference/mcp-configuration">Visual Studio Code</see></description></item>
    ///         <item><description><see href="https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/add-mcp-servers">GitHub Copilot CLI</see></description></item>
    ///     </list>
    /// </remarks>
    public static IReadOnlyList<AiClient> CreateAll(AiClientFolders folders)
    {
        var claudeCodePath = Path.Combine(folders.ClaudeCode, ".claude.json");
        var geminiPath = Path.Combine(folders.Gemini, "settings.json");

        return
        [
            new AiClient
            {
                Name = "Claude Code",
                SettingsPath = claudeCodePath,
                InstallationPaths = [claudeCodePath],
                Format = new JsonFormat { HasType = true },
                RequiresRestart = true
            },
            new AiClient
            {
                Name = "Claude Desktop",
                SettingsPath = Path.Combine(folders.ClaudeDesktop, "claude_desktop_config.json"),
                InstallationPaths = [folders.ClaudeDesktop],
                Format = new JsonFormat(),
                RequiresRestart = true
            },
            new AiClient
            {
                Name = "Codex",
                SettingsPath = Path.Combine(folders.Codex, "config.toml"),
                InstallationPaths = [folders.Codex],
                Format = new TomlFormat(),
                RequiresRestart = true
            },
            new AiClient
            {
                Name = "Cursor",
                SettingsPath = Path.Combine(folders.Cursor, "mcp.json"),
                InstallationPaths = [folders.Cursor],
                Format = new JsonFormat { HasType = true },
                RequiresRestart = true
            },

            // Google Antigravity has its folders in the folder of Gemini CLI
            new AiClient
            {
                Name = "Gemini CLI",
                SettingsPath = geminiPath,
                InstallationPaths = [geminiPath],
                Format = new JsonFormat(),
                RequiresRestart = true
            },
            new AiClient
            {
                Name = "GitHub Copilot in JetBrains IDEs",
                SettingsPath = Path.Combine(folders.GitHubCopilotJetBrains, "mcp.json"),
                InstallationPaths = [folders.GitHubCopilotJetBrains],
                Format = new JsonFormat { ServersProperty = "servers" }
            },
            new AiClient
            {
                Name = "Google Antigravity",
                SettingsPath = Path.Combine(folders.Antigravity, "config", "mcp_config.json"),
                InstallationPaths = [Path.Combine(folders.Antigravity, "config"), Path.Combine(folders.Antigravity, "antigravity*")],
                Format = new JsonFormat()
            },
            new AiClient
            {
                Name = "JetBrains Air",
                SettingsPath = Path.Combine(folders.JetBrainsAir, "mcp", "mcp.json"),
                InstallationPaths = [folders.JetBrainsAir],
                Format = new JsonFormat()
            },
            new AiClient
            {
                Name = "Junie",
                SettingsPath = Path.Combine(folders.Junie, "mcp", "mcp.json"),
                InstallationPaths = [folders.Junie],
                Format = new JsonFormat()
            },
            new AiClient
            {
                Name = "Kiro",
                SettingsPath = Path.Combine(folders.Kiro, "settings", "mcp.json"),
                InstallationPaths = [folders.Kiro],
                Format = new JsonFormat()
            },

            // Visual Studio 2022 and 2026 have a folder for each installation
            new AiClient
            {
                Name = "Visual Studio",
                SettingsPath = Path.Combine(folders.Profile, ".mcp.json"),
                InstallationPaths = [Path.Combine(folders.VisualStudio, "17.0_*"), Path.Combine(folders.VisualStudio, "18.0_*")],
                Format = new JsonFormat { ServersProperty = "servers", HasType = true }
            },

            // Both applications read one file
            new AiClient
            {
                Name = "Visual Studio Code and GitHub Copilot CLI",
                SettingsPath = Path.Combine(folders.GitHubCopilot, "mcp-config.json"),
                InstallationPaths = [folders.VisualStudioCode, folders.GitHubCopilot],
                Format = new JsonFormat { HasType = true, HasTools = true }
            }
        ];
    }

    private static bool Exists(string path)
    {
        if (!path.EndsWith('*'))
        {
            return Path.Exists(path);
        }

        var folder = new DirectoryInfo(Path.GetDirectoryName(path)!);

        return folder.Exists && folder.EnumerateDirectories(Path.GetFileName(path)).Any();
    }
}

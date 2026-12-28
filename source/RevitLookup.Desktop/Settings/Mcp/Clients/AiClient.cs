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
    ///     Gets or initializes the path of the file or the folder that the application creates on the computer.
    /// </summary>
    public required string InstallationPath { get; init; }

    /// <summary>
    ///     Gets or initializes the format of the file with the MCP servers.
    /// </summary>
    public required IClientFormat Format { get; init; }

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
    ///         <item><description><see href="https://junie.jetbrains.com/docs/junie-cli-mcp-configuration.html">Junie</see></description></item>
    ///         <item><description><see href="https://code.visualstudio.com/docs/agents/reference/mcp-configuration">Visual Studio Code</see></description></item>
    ///     </list>
    /// </remarks>
    public static IReadOnlyList<AiClient> CreateAll(AiClientFolders folders)
    {
        var claudeCodePath = Path.Combine(folders.ClaudeCode, ".claude.json");

        return
        [
            new AiClient
            {
                Name = "Claude Code",
                SettingsPath = claudeCodePath,
                InstallationPath = claudeCodePath,
                Format = new JsonFormat { HasType = true }
            },
            new AiClient
            {
                Name = "Claude Desktop",
                SettingsPath = Path.Combine(folders.ClaudeDesktop, "claude_desktop_config.json"),
                InstallationPath = folders.ClaudeDesktop,
                Format = new JsonFormat()
            },
            new AiClient
            {
                Name = "Codex",
                SettingsPath = Path.Combine(folders.Codex, "config.toml"),
                InstallationPath = folders.Codex,
                Format = new TomlFormat()
            },
            new AiClient
            {
                Name = "Cursor",
                SettingsPath = Path.Combine(folders.Cursor, "mcp.json"),
                InstallationPath = folders.Cursor,
                Format = new JsonFormat { HasType = true }
            },
            new AiClient
            {
                Name = "Junie",
                SettingsPath = Path.Combine(folders.Junie, "mcp", "mcp.json"),
                InstallationPath = folders.Junie,
                Format = new JsonFormat()
            },
            new AiClient
            {
                Name = "Visual Studio Code",
                SettingsPath = Path.Combine(folders.VisualStudioCodeAgent, "mcp-config.json"),
                InstallationPath = folders.VisualStudioCode,
                Format = new JsonFormat { HasType = true, HasTools = true }
            }
        ];
    }
}

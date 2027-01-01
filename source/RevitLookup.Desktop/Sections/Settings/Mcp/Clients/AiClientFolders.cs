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

namespace RevitLookup.Desktop.Sections.Settings.Mcp.Clients;

/// <summary>
///     Represents the folders with the settings of the AI clients.
/// </summary>
internal sealed record AiClientFolders
{
    /// <summary>
    ///     Gets the folders of the current user.
    /// </summary>
    /// <remarks>Claude Code, Codex, Gemini CLI, and GitHub Copilot read their folders from environment variables.</remarks>
    public static AiClientFolders CurrentUser { get; } = CreateForCurrentUser();

    /// <summary>
    ///     Gets or initializes the folder with the folders of Google Antigravity.
    /// </summary>
    /// <remarks>The default folder of Gemini CLI has the same path.</remarks>
    public required string Antigravity { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of Claude Code.
    /// </summary>
    public required string ClaudeCode { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of Claude Desktop.
    /// </summary>
    public required string ClaudeDesktop { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of Codex.
    /// </summary>
    public required string Codex { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of Cursor.
    /// </summary>
    public required string Cursor { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of Gemini CLI.
    /// </summary>
    public required string Gemini { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of GitHub Copilot CLI.
    /// </summary>
    /// <remarks>The agent of Visual Studio Code reads the same folder.</remarks>
    public required string GitHubCopilot { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of the plugin GitHub Copilot for JetBrains IDEs.
    /// </summary>
    /// <remarks>All JetBrains IDEs share the folder.</remarks>
    public required string GitHubCopilotJetBrains { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of JetBrains Air.
    /// </summary>
    public required string JetBrainsAir { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of Junie.
    /// </summary>
    public required string Junie { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of Kiro.
    /// </summary>
    public required string Kiro { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of the user.
    /// </summary>
    /// <remarks>Visual Studio reads the MCP servers from a file in this folder.</remarks>
    public required string Profile { get; init; }

    /// <summary>
    ///     Gets or initializes the folder with a separate folder for each installed Visual Studio.
    /// </summary>
    public required string VisualStudio { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of the user settings of Visual Studio Code.
    /// </summary>
    public required string VisualStudioCode { get; init; }

    /// <summary>
    ///     Creates the default folders of a user.
    /// </summary>
    /// <param name="profilePath">The folder of the user.</param>
    /// <param name="roamingPath">The folder of the application data that moves with the user to another computer.</param>
    /// <param name="localPath">The folder of the application data that belongs to this computer.</param>
    /// <returns>The folders.</returns>
    /// <remarks>Claude Desktop from the Microsoft Store has its settings in the folder of its package.</remarks>
    public static AiClientFolders Create(string profilePath, string roamingPath, string localPath)
    {
        var claudePackagePath = Path.Combine(localPath, "Packages", "Claude_pzs8sxrjxfjjc", "LocalCache", "Roaming", "Claude");

        return new AiClientFolders
        {
            Antigravity = Path.Combine(profilePath, ".gemini"),
            ClaudeCode = profilePath,
            ClaudeDesktop = Directory.Exists(claudePackagePath) ? claudePackagePath : Path.Combine(roamingPath, "Claude"),
            Codex = Path.Combine(profilePath, ".codex"),
            Cursor = Path.Combine(profilePath, ".cursor"),
            Gemini = Path.Combine(profilePath, ".gemini"),
            GitHubCopilot = Path.Combine(profilePath, ".copilot"),
            GitHubCopilotJetBrains = Path.Combine(localPath, "github-copilot", "intellij"),
            JetBrainsAir = Path.Combine(profilePath, ".jetbrains"),
            Junie = Path.Combine(profilePath, ".junie"),
            Kiro = Path.Combine(profilePath, ".kiro"),
            Profile = profilePath,
            VisualStudio = Path.Combine(localPath, "Microsoft", "VisualStudio"),
            VisualStudioCode = Path.Combine(roamingPath, "Code", "User")
        };
    }

    private static AiClientFolders CreateForCurrentUser()
    {
        var folders = Create(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));

        return folders with
        {
            ClaudeCode = GetPath("CLAUDE_CONFIG_DIR", folders.ClaudeCode),
            Codex = GetPath("CODEX_HOME", folders.Codex),
            Gemini = Environment.GetEnvironmentVariable("GEMINI_CLI_HOME") is { Length: > 0 } geminiHome ? Path.Combine(geminiHome, ".gemini") : folders.Gemini,
            GitHubCopilot = GetPath("COPILOT_HOME", folders.GitHubCopilot)
        };
    }

    private static string GetPath(string variable, string defaultPath)
    {
        return Environment.GetEnvironmentVariable(variable) is { Length: > 0 } path ? path : defaultPath;
    }
}

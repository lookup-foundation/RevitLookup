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

using RevitLookup.Desktop.Settings.CommandLine;

namespace RevitLookup.Desktop.Settings.Mcp.Clients;

/// <summary>
///     Represents the entry of an MCP server in the settings of an AI client.
/// </summary>
/// <param name="Command">The name or the path of the program that the client starts, or <see langword="null" /> if the entry has no program.</param>
/// <param name="Arguments">The arguments of the program.</param>
internal sealed record ServerEntry(string? Command, IReadOnlyList<string> Arguments)
{
    /// <summary>
    ///     The name of the server of RevitLookup in the settings of each client.
    /// </summary>
    public const string Name = "revitlookup";

    /// <summary>
    ///     Gets the entry that starts the command line installed next to the window.
    /// </summary>
    public static ServerEntry Installed { get; } = new(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "Cli", OperatingSystem.IsWindows() ? "RevitLookup.Cli.exe" : "RevitLookup.Cli")), ["mcp"]);

    /// <summary>
    ///     Gets the entry that starts the command of all installed versions by its name.
    /// </summary>
    public static ServerEntry Shared { get; } = Installed with { Command = TerminalFolders.ProgramName };

    /// <summary>
    ///     Determines whether another entry starts the same program with the same arguments.
    /// </summary>
    /// <param name="other">The other entry.</param>
    /// <returns><see langword="true" /> if both entries start the same server; otherwise, <see langword="false" />.</returns>
    public bool IsSameServer(ServerEntry other)
    {
        return string.Equals(Command, other.Command, StringComparison.OrdinalIgnoreCase) && Arguments.SequenceEqual(other.Arguments);
    }
}

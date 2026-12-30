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

using CommunityToolkit.Mvvm.ComponentModel;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Settings.Mcp.Clients;

namespace RevitLookup.Desktop.Settings.CommandLine;

/// <summary>
///     Represents the page that explains the command line.
/// </summary>
/// <param name="launcherFolders">The folders in which the installer puts the launcher.</param>
/// <param name="terminalFolders">The folders in which a new terminal finds the command.</param>
internal sealed partial class CommandLinePageViewModel(LauncherFolders launcherFolders, TerminalFolders terminalFolders) : SettingsPageViewModel
{
    /// <inheritdoc />
    public override string Name => "Command Line";

    /// <inheritdoc />
    public override Symbol Icon => Symbol.WindowConsole;

    /// <inheritdoc />
    public override bool HasDefaults => false;

    /// <summary>
    ///     Gets the full path of the launcher, or of the program next to the window if no launcher is installed.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Availability))]
    public partial string ProgramPath { get; private set; } = ServerEntry.Installed.Command!;

    /// <summary>
    ///     Gets a value indicating whether a new terminal finds the program by its name.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Availability))]
    public partial bool IsInPath { get; private set; }

    /// <summary>
    ///     Gets the way to start the program.
    /// </summary>
    public string Availability => IsInPath ? "Works in every new terminal" : $"Start it by its full path: {ProgramPath}";

    /// <summary>
    ///     Gets the commands with their purpose.
    /// </summary>
    public IReadOnlyList<CommandExample> Commands { get; } =
    [
        new("revitlookup session list", "List the open Revit sessions and their documents"),
        new("revitlookup find --category Walls --where \"Length > 5000\" --limit 50", "Find elements in the open document"),
        new("revitlookup get 850211 850218 --json WallType.Name,Width", "Read members of elements by their IDs"),
        new("revitlookup set 850211 850218 --parameter Mark=W-12 --parameter \"Comments=Checked\"", "Change parameters of elements"),
        new("revitlookup run check-walls.cs", "Run a C# script in Revit"),
        new("revitlookup mcp", "Start the MCP server for an AI client")
    ];

    /// <summary>
    ///     Finds the launcher and searches for it in the folders of a new terminal.
    /// </summary>
    public void Refresh()
    {
        ProgramPath = launcherFolders.FindLauncher() ?? ServerEntry.Installed.Command!;
        IsInPath = terminalFolders.Contains(TerminalFolders.ProgramName);
    }
}

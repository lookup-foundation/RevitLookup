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

using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.CommandLine;
using RevitLookup.Desktop.Objects.Copying;

namespace RevitLookup.Desktop.Sections.Settings.CommandLine;

/// <summary>
///     Represents the page that explains the command line.
/// </summary>
/// <param name="program">The program for a terminal.</param>
/// <param name="terminal">The terminal of the current user.</param>
/// <param name="timeProvider">The clock.</param>
internal sealed partial class CommandLinePageViewModel(TerminalProgram program, Terminal terminal, TimeProvider timeProvider) : SettingsPageViewModel
{
    /// <inheritdoc />
    public override string Name => "Command Line";

    /// <inheritdoc />
    public override Symbol Icon => Symbol.WindowConsole;

    /// <summary>
    ///     Gets a value indicating whether a new terminal finds the program by its name.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CommandsDescription))]
    public partial bool IsInPath { get; private set; }

    /// <summary>
    ///     Gets the text about the program name in the copied commands, or <see langword="null" /> if a new terminal finds the program by its name.
    /// </summary>
    public string? CommandsDescription => IsInPath ? null : "Copied commands contain the full path to the program";

    /// <summary>
    ///     Gets the reason why the terminal didn't open, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial string? FailureText { get; private set; }

    /// <summary>
    ///     Gets the tasks with their commands.
    /// </summary>
    public IReadOnlyList<CommandExample> Commands { get; } =
    [
        new(Symbol.WindowMultiple, "List open models", "revitlookup session list", new CopyConfirmation(timeProvider)),
        new(Symbol.Search, "Find elements", "revitlookup find --category Walls", new CopyConfirmation(timeProvider)),
        new(Symbol.TextBulletListSquare, "Read the selected elements", "revitlookup get Selection", new CopyConfirmation(timeProvider)),
        new(Symbol.Edit, "Change a parameter", "revitlookup set 850211 --parameter Comments=Checked", new CopyConfirmation(timeProvider)),
        new(Symbol.Script, "Run a C# script", "revitlookup run check-walls.cs", new CopyConfirmation(timeProvider))
    ];

    /// <summary>
    ///     Gets the task that shows the other commands.
    /// </summary>
    public IReadOnlyList<CommandExample> HelpCommands { get; } = [new(Symbol.QuestionCircle, "Show all commands", "revitlookup --help", new CopyConfirmation(timeProvider))];

    /// <summary>
    ///     Searches for the program in the folders of a new terminal.
    /// </summary>
    public void Refresh()
    {
        IsInPath = program.IsInPath;
        FailureText = null;
    }

    /// <summary>
    ///     Creates the text of a command for the clipboard.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <returns>The command that a new terminal can run.</returns>
    public string CreateCopyText(CommandExample command)
    {
        return program.CompleteCommand(command.Text);
    }

    [RelayCommand]
    private void OpenTerminal()
    {
        try
        {
            terminal.Open();
            FailureText = null;
        }
        catch (Win32Exception exception)
        {
            // The message of the exception also contains the name and the folder of the program
            FailureText = $"Can't open the terminal: {new Win32Exception(exception.NativeErrorCode).Message}";
        }
    }
}

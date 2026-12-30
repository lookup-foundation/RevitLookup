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

using System.Text.RegularExpressions;
using RevitLookup.Desktop.Settings.Mcp.Clients;

namespace RevitLookup.Desktop.Settings.CommandLine;

/// <summary>
///     Represents the program <c>revitlookup</c>, whose commands a person pastes in a terminal.
/// </summary>
/// <param name="launcherFolders">The folders in which the installer puts the launcher.</param>
/// <param name="terminalFolders">The folders in which a new terminal finds the program.</param>
/// <remarks>The commands have the syntax of PowerShell, the default shell of Windows Terminal. A command without a character that is special in PowerShell also runs in other shells.</remarks>
internal sealed partial class TerminalProgram(LauncherFolders launcherFolders, TerminalFolders terminalFolders)
{
    /// <summary>
    ///     Gets a value indicating whether a new terminal finds the program by its name.
    /// </summary>
    public bool IsInPath => terminalFolders.Contains(TerminalFolders.ProgramName);

    /// <summary>
    ///     Creates the text of a command that a new terminal can run.
    /// </summary>
    /// <param name="command">The command with the name of the program, for example <c>revitlookup session list</c>.</param>
    /// <returns>The same command, or the command with the full path of the program if the terminal doesn't find its name.</returns>
    public string CompleteCommand(string command)
    {
        if (IsInPath)
        {
            return command;
        }

        var path = launcherFolders.FindLauncher() ?? ServerEntry.Installed.Command!;

        return $"{(PlainPathPattern.IsMatch(path) ? path : $"& {Quote(path)}")}{command[TerminalFolders.ProgramName.Length..]}";
    }

    /// <summary>
    ///     Encloses a text in double quotation marks.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The string of PowerShell with the same text.</returns>
    public static string Quote(string text)
    {
        return $"\"{SpecialCharacterPattern.Replace(text, static match => match.Value is "$" or "`" ? $"`{match.Value}" : $"{match.Value}{match.Value}")}\"";
    }

    /// <summary>
    ///     Matches a path that PowerShell and the Command Prompt start without quotation marks.
    /// </summary>
    [GeneratedRegex(@"^[\w.:\\/-]+$")]
    private static partial Regex PlainPathPattern { get; }

    /// <summary>
    ///     Matches a character that starts an expression or ends a string between double quotation marks.
    /// </summary>
    /// <remarks>PowerShell also accepts <see href="https://learn.microsoft.com/en-us/powershell/scripting/lang-spec/chapter-02#2352-string-literals">typographic quotation marks</see>.</remarks>
    [GeneratedRegex("""[$`"\u201C\u201D\u201E]""")]
    private static partial Regex SpecialCharacterPattern { get; }
}

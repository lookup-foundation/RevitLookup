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

namespace RevitLookup.Desktop.Settings.CommandLine;

/// <summary>
///     Represents the folders in which a new terminal finds a program by its name.
/// </summary>
/// <param name="readPaths">The function that reads the values of the variable <c>PATH</c>.</param>
internal sealed class TerminalFolders(Func<IEnumerable<string?>> readPaths)
{
    /// <summary>
    ///     The name of the program of RevitLookup in a terminal.
    /// </summary>
    public const string ProgramName = "revitlookup";

    /// <summary>
    ///     The name of the environment variable with the folders.
    /// </summary>
    public const string VariableName = "PATH";

    /// <summary>
    ///     Gets the folders of the current user.
    /// </summary>
    public static TerminalFolders CurrentUser { get; } = new(ReadPaths);

    /// <summary>
    ///     Gets the value of the variable <c>PATH</c> in a new terminal.
    /// </summary>
    public string PathVariable => string.Join(Path.PathSeparator, readPaths().OfType<string>());

    /// <summary>
    ///     Determines whether a new terminal finds a program.
    /// </summary>
    /// <param name="programName">The name of the program without an extension.</param>
    /// <returns><see langword="true" /> if a folder contains the program; otherwise, <see langword="false" />.</returns>
    public bool Contains(string programName)
    {
        var fileName = GetFileName(programName);

        return PathVariable
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(folder => File.Exists(Path.Combine(folder.Trim('"'), fileName)));
    }

    /// <summary>
    ///     Gets the name of the file of a program on the current operating system.
    /// </summary>
    /// <param name="programName">The name of the program without an extension.</param>
    /// <returns>The name with the extension of the operating system.</returns>
    public static string GetFileName(string programName)
    {
        return OperatingSystem.IsWindows() ? $"{programName}.exe" : programName;
    }

    // The process has the variable of the moment when Revit started. An installer changes the values of the computer and the user.
    private static IEnumerable<string?> ReadPaths()
    {
        return OperatingSystem.IsWindows()
            ? [Environment.GetEnvironmentVariable(VariableName, EnvironmentVariableTarget.Machine), Environment.GetEnvironmentVariable(VariableName, EnvironmentVariableTarget.User)]
            : [Environment.GetEnvironmentVariable(VariableName)];
    }
}

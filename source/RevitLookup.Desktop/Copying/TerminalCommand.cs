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
using RevitLookup.Desktop.Settings.CommandLine;

namespace RevitLookup.Desktop.Copying;

/// <summary>
///     Creates the command that reads values in a terminal.
/// </summary>
internal static partial class TerminalCommand
{
    /// <summary>
    ///     Creates the command that reads the values at paths.
    /// </summary>
    /// <param name="paths">The paths with double quotation marks around the keys, for example <c>850211.Parameters["Mark"]</c>.</param>
    /// <returns>The command, for example <c>revitlookup get "850211.Parameters['Mark']"</c>, or an empty text without a path.</returns>
    public static string Create(IEnumerable<string> paths)
    {
        var arguments = paths.Select(FormatArgument).ToArray();

        return arguments.Length == 0 ? string.Empty : $"{TerminalFolders.ProgramName} get {string.Join(' ', arguments)}";
    }

    // The program also accepts a key between apostrophes, which need no escape character in a terminal
    private static string FormatArgument(string path)
    {
        return TerminalProgram.Quote(QuotationMarkPattern.Replace(path, static match => match.Value switch
        {
            "\"" => "'",
            "'" => @"\'",
            var escapedCharacter => escapedCharacter
        }));
    }

    /// <summary>
    ///     Matches a character with a backslash before it, a quotation mark, or an apostrophe.
    /// </summary>
    [GeneratedRegex("""\\.|["']""")]
    private static partial Regex QuotationMarkPattern { get; }
}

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

using System.Text;

namespace RevitLookup.Cli.Output;

/// <summary>
///     Formats rows as a table.
/// </summary>
internal static class TextTable
{
    private const int ColumnGap = 2;

    /// <summary>
    ///     Formats a table.
    /// </summary>
    /// <param name="headers">The headers of the columns.</param>
    /// <param name="rows">The cells of each row.</param>
    /// <param name="hasAlignedColumns"><see langword="true" /> to align the columns with spaces; <see langword="false" /> to separate them with a tab.</param>
    /// <returns>One line for the headers and one line for each row. A space replaces a line break in a cell.</returns>
    public static string Format(string[] headers, IEnumerable<string[]> rows, bool hasAlignedColumns)
    {
        var lines = rows.Select(static row => Array.ConvertAll(row, static cell => cell.ReplaceLineEndings(" "))).Prepend(headers).ToArray();

        return hasAlignedColumns ? Align(lines) : string.Concat(lines.Select(static line => $"{string.Join('\t', line)}{Environment.NewLine}"));
    }

    private static string Align(string[][] lines)
    {
        var widths = lines[0].Select((_, column) => lines.Max(line => line[column].Length) + ColumnGap).ToArray();
        var text = new StringBuilder();

        foreach (var line in lines)
        {
            var cells = line.Select((cell, column) => cell.PadRight(widths[column]));
            text.AppendLine(string.Concat(cells).TrimEnd());
        }

        return text.ToString();
    }
}

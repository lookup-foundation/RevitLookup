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

namespace RevitLookup.Launcher.Sessions;

/// <summary>
///     Formats the sessions of all versions as the program of one version formats its own.
/// </summary>
internal static class SessionText
{
    private const int ColumnGap = 2;

    /// <summary>
    ///     Formats the sessions as a table.
    /// </summary>
    /// <param name="sessions">The sessions.</param>
    /// <returns>One line for the headers and one line for each session.</returns>
    public static string FormatTable(IEnumerable<OpenSession> sessions)
    {
        var lines = sessions
            .Select(static session => (session.Id, Version: session.RevitVersion, Documents: string.Join(", ", session.Documents).ReplaceLineEndings(" ")))
            .Prepend((Id: "ID", Version: "REVIT", Documents: "DOCUMENTS"))
            .ToArray();

        var idWidth = lines.Max(static line => line.Id.Length) + ColumnGap;
        var versionWidth = lines.Max(static line => line.Version.Length) + ColumnGap;
        var text = new StringBuilder();

        foreach (var line in lines)
        {
            text.AppendLine($"{line.Id.PadRight(idWidth)}{line.Version.PadRight(versionWidth)}{line.Documents}".TrimEnd());
        }

        return text.ToString();
    }

    /// <summary>
    ///     Formats the fields of the sessions as JSON.
    /// </summary>
    /// <param name="sessions">The sessions.</param>
    /// <param name="fields">The names of the fields.</param>
    /// <returns>The array with one object for each session.</returns>
    public static string FormatJson(IEnumerable<OpenSession> sessions, IReadOnlyList<string> fields)
    {
        var objects = sessions
            .Select(session => fields.Select(field => $"\"{field}\": {session.Fields.GetProperty(field).GetRawText()}"))
            .Select(static values => $"    {{ {string.Join(", ", values)} }}")
            .ToArray();

        return objects.Length == 0 ? $"[]{Environment.NewLine}" : $"[{Environment.NewLine}{string.Join($",{Environment.NewLine}", objects)}{Environment.NewLine}]{Environment.NewLine}";
    }
}

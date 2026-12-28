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
using RevitLookup.Desktop.RevitIni.Format;

namespace RevitLookup.Desktop.RevitIni.Defaults;

/// <summary>
///     Reads the settings that Revit writes to the journal at its end.
/// </summary>
/// <remarks>The journal contains the values that the session used, including the entries that <c>Revit.ini</c> doesn't contain.</remarks>
internal static class JournalOptions
{
    private const string Header = "[Jrn.SessionOptions]";
    private const string Separator = " Rvt.Attr.";

    /// <summary>
    ///     Finds the settings of the last finished session.
    /// </summary>
    /// <param name="currentJournalPath">The path of the journal that the running Revit writes.</param>
    /// <returns>The values, or an empty dictionary if no journal contains them.</returns>
    /// <exception cref="IOException">The folder or a journal is not available.</exception>
    /// <remarks>A session that ended with a crash has no settings in its journal.</remarks>
    public static IReadOnlyDictionary<EntryKey, string> FindLast(string currentJournalPath)
    {
        var currentJournal = new FileInfo(currentJournalPath);

        return currentJournal.Directory!.EnumerateFiles("journal*.txt")
            .Where(journal => !journal.Name.Equals(currentJournal.Name, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(static journal => journal.LastWriteTimeUtc)
            .Select(static journal => FindLine(journal))
            .FirstOrDefault(static line => line is not null) is { } line
            ? Parse(line)
            : new Dictionary<EntryKey, string>();
    }

    /// <summary>
    ///     Parses the line with the settings.
    /// </summary>
    /// <param name="line">The line, for example <c>' [Jrn.SessionOptions] Rvt.Attr.Graphics.AntiAliasing: 1</c>.</param>
    /// <returns>The values.</returns>
    public static IReadOnlyDictionary<EntryKey, string> Parse(string line)
    {
        var options = new Dictionary<EntryKey, string>();
        foreach (var option in line.Split(Separator).Skip(1))
        {
            var sectionEnd = option.IndexOf('.');
            var nameEnd = option.IndexOf(':', sectionEnd + 1);

            if (sectionEnd > 0 && nameEnd > 0)
            {
                options[new EntryKey(option[..sectionEnd], option[(sectionEnd + 1)..nameEnd])] = option[(nameEnd + 1)..].Trim();
            }
        }

        return options;
    }

    private static string? FindLine(FileInfo journal)
    {
        // Another Revit can write its journal at the same time
        using var stream = new FileStream(journal.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream, Encoding.Latin1);

        string? lastLine = null;
        while (reader.ReadLine() is { } line)
        {
            if (line.Contains(Header, StringComparison.Ordinal))
            {
                lastLine = line;
            }
        }

        return lastLine is null ? null : Decode(Encoding.Latin1.GetBytes(lastLine));
    }

    // Revit writes the lines of one journal in UTF-8 or in the encoding of Windows
    private static string Decode(byte[] line)
    {
        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(line);
        }
        catch (DecoderFallbackException)
        {
            return SystemEncoding.Create().GetString(line);
        }
    }
}

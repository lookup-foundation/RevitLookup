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
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Tools;
using RevitLookup.Desktop.RevitIni.Format;

namespace RevitLookup.Desktop.RevitIni.Defaults;

/// <summary>
///     Reads the values that the entries have in a new installation of Revit.
/// </summary>
internal static partial class DefaultValues
{
    /// <summary>
    ///     Reads the file for new users and the journal of the last finished session.
    /// </summary>
    /// <param name="configuration">The paths of both sources.</param>
    /// <param name="userDocument">The file of the user at the start of the window process.</param>
    /// <param name="logger">The logger of the failures.</param>
    /// <returns>The default values. An entry without a known default value is missing.</returns>
    /// <remarks>The journal contains the value in use. It is the default value only if the file of the user doesn't change the entry.</remarks>
    public static IReadOnlyDictionary<EntryKey, string> Read(RevitConfiguration configuration, IniDocument userDocument, ILogger logger)
    {
        var values = ReadDefaultFile(configuration.DefaultPath, logger);
        foreach (var (key, value) in ReadJournal(configuration.JournalPath, logger))
        {
            if (userDocument.Entries.GetValueOrDefault(key) is not { IsEnabled: true })
            {
                values.TryAdd(key, value);
            }
        }

        return values;
    }

    private static Dictionary<EntryKey, string> ReadDefaultFile(string path, ILogger logger)
    {
        try
        {
            return new IniFile(path).Read().Entries.Values
                .Where(static entry => entry.IsEnabled)
                .ToDictionary(static entry => entry.Key, static entry => entry.Value);
        }
        catch (IniFileException exception)
        {
            LogSourceFailed(logger, exception, path);

            return [];
        }
    }

    private static IReadOnlyDictionary<EntryKey, string> ReadJournal(string currentJournalPath, ILogger logger)
    {
        try
        {
            return JournalOptions.FindLast(currentJournalPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            LogSourceFailed(logger, exception, currentJournalPath);

            return new Dictionary<EntryKey, string>();
        }
    }

    [LoggerMessage(LogLevel.Warning, "The default values of Revit.ini could not be read from {FilePath}")]
    private static partial void LogSourceFailed(ILogger logger, Exception exception, string filePath);
}

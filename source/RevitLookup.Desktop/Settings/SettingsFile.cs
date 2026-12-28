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

using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Logging;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Settings;

/// <summary>
///     Represents a file with settings of one version of Revit.
/// </summary>
/// <typeparam name="TSettings">The immutable type of the settings, whose new instance contains the defaults.</typeparam>
/// <param name="fileName">The name of the file.</param>
/// <param name="typeInfo">The JSON contract of the settings.</param>
/// <param name="folders">The folders of the user.</param>
/// <param name="session">The session with the version of Revit.</param>
/// <param name="logger">The logger of the failures.</param>
/// <remarks>The user interface thread reads and changes the settings.</remarks>
internal sealed partial class SettingsFile<TSettings>(string fileName, JsonTypeInfo<TSettings> typeInfo, ProductFolders folders, RevitSession session, ILogger<SettingsFile<TSettings>> logger) where TSettings : class, new()
{
    /// <summary>
    ///     An event that is raised after a change of the settings.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    ///     Gets the current settings.
    /// </summary>
    /// <remarks>The first access reads the file. The defaults replace a missing or damaged file.</remarks>
    public TSettings Current
    {
        get => field ??= Read();
        private set;
    }

    private string FilePath => Path.Combine(folders.RoamingPath, session.RevitVersion, "Settings", fileName);

    /// <summary>
    ///     Changes the settings and writes them to the file.
    /// </summary>
    /// <param name="change">The function that creates the new settings from the current ones.</param>
    /// <remarks>The file contains the change when the method returns, because the process ends together with Revit.</remarks>
    public void Update(Func<TSettings, TSettings> change)
    {
        var settings = change(Current);
        if (settings.Equals(Current))
        {
            return;
        }

        Current = settings;
        Write(settings);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private TSettings Read()
    {
        try
        {
            using var stream = File.OpenRead(FilePath);

            return JsonSerializer.Deserialize(stream, typeInfo) ?? new TSettings();
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return new TSettings();
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            LogReadFailed(logger, exception, FilePath);
            return new TSettings();
        }
    }

    private void Write(TSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

            // The move replaces the file in one step. The previous file remains if the process ends during the write.
            var temporaryPath = $"{FilePath}.{Environment.ProcessId}.tmp";
            using (var stream = File.Create(temporaryPath))
            {
                JsonSerializer.Serialize(stream, settings, typeInfo);
            }

            File.Move(temporaryPath, FilePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogWriteFailed(logger, exception, FilePath);
        }
    }

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be read; the defaults apply")]
    private static partial void LogReadFailed(ILogger logger, Exception exception, string filePath);

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be written")]
    private static partial void LogWriteFailed(ILogger logger, Exception exception, string filePath);
}

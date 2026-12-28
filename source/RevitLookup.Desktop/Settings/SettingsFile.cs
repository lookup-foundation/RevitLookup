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
using System.Text.Json.Nodes;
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
/// <remarks>
///     The user interface thread reads and changes the settings.
///     The add-in and the windows of several Revit processes use the same file. The settings follow the changes of another process, and a write preserves them together with the fields of a later version.
/// </remarks>
internal sealed partial class SettingsFile<TSettings>(string fileName, JsonTypeInfo<TSettings> typeInfo, ProductFolders folders, RevitSession session, ILogger<SettingsFile<TSettings>> logger) : IDisposable where TSettings : class, new()
{
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private readonly List<Func<TSettings, TSettings>> _unsavedChanges = [];
    private FileSystemWatcher? _watcher;

    /// <summary>
    ///     An event that is raised after a change of the settings in this process or in another one.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    ///     Gets the current settings.
    /// </summary>
    /// <remarks>The first access reads the file. The defaults replace a missing or damaged file.</remarks>
    public TSettings Current
    {
        get => field ??= Open();
        private set;
    }

    private string FilePath => Path.Combine(folders.RoamingPath, session.RevitVersion, "Settings", fileName);

    /// <summary>
    ///     Changes the settings and writes them to the file.
    /// </summary>
    /// <param name="change">The function that creates the new settings from the previous ones.</param>
    /// <remarks>
    ///     The file contains the change when the method returns, because the process ends together with Revit.
    ///     If another program blocks the file, the next change also writes this one.
    /// </remarks>
    public void Update(Func<TSettings, TSettings> change)
    {
        var settings = change(Current);
        if (settings.Equals(Current))
        {
            return;
        }

        Current = settings;
        _unsavedChanges.Add(change);
        SaveChanges();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _watcher?.Dispose();
    }

    private TSettings Open()
    {
        Watch();

        return Read();
    }

    private void Watch()
    {
        try
        {
            // Windows reports the changes of an existing folder
            var directory = Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

            // Another process writes a temporary file and gives it the name of the settings
            _watcher = new FileSystemWatcher(directory.FullName, fileName);
            _watcher.Created += OnWatcherFileChanged;
            _watcher.Changed += OnWatcherFileChanged;
            _watcher.Renamed += OnWatcherFileChanged;
            _watcher.EnableRaisingEvents = true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogWatchFailed(logger, exception, FilePath);
        }
    }

    private void OnWatcherFileChanged(object sender, FileSystemEventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => ReadChanges(), state: null);
    }

    private void ReadChanges()
    {
        TSettings settings;

        try
        {
            settings = _unsavedChanges.Aggregate(ParseFields().Deserialize(typeInfo)!, static (settings, change) => change(settings));
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            LogReadChangesFailed(logger, exception, FilePath);

            return;
        }

        // The file also changes after a write of this process. Two records with equal lists aren't equal, but their fields are.
        if (!JsonNode.DeepEquals(SerializeFields(settings), SerializeFields(Current)))
        {
            Current = settings;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private TSettings Read()
    {
        try
        {
            if (ReadFields() is { } fields)
            {
                return fields.Deserialize(typeInfo)!;
            }

            if (File.Exists(FilePath))
            {
                WriteFields(SerializeFields(new TSettings()));
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogReadFailed(logger, exception, FilePath);
        }

        return new TSettings();
    }

    private void SaveChanges()
    {
        try
        {
            if (ReadFields() is { } fields)
            {
                var savedSettings = fields.Deserialize(typeInfo)!;
                Current = _unsavedChanges.Aggregate(savedSettings, static (settings, change) => change(settings));
                ReplaceFields(fields, SerializeFields(savedSettings), SerializeFields(Current));
                WriteFields(fields);
            }
            else
            {
                WriteFields(SerializeFields(Current));
            }

            _unsavedChanges.Clear();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogWriteFailed(logger, exception, FilePath);
        }
    }

    /// <summary>
    ///     Reads the fields of the file, including the ones of a later version.
    /// </summary>
    /// <returns>The fields, or <see langword="null" /> if the file is missing or damaged.</returns>
    private JsonObject? ReadFields()
    {
        try
        {
            return ParseFields();
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (JsonException exception)
        {
            LogDamaged(logger, exception, FilePath);

            return null;
        }
    }

    private JsonObject ParseFields()
    {
        // The add-in and another window can replace the file during the read
        using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var fields = JsonNode.Parse(stream, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false }) as JsonObject ?? throw new JsonException("The content must be a JSON object.");
        _ = fields.Deserialize(typeInfo);

        return fields;
    }

    private void WriteFields(JsonObject fields)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

        // The move replaces the file in one step. The previous file remains if the process ends during the write.
        var temporaryPath = $"{FilePath}.{Environment.ProcessId}.tmp";
        try
        {
            using (var stream = File.Create(temporaryPath))
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                fields.WriteTo(writer);
            }

            File.Move(temporaryPath, FilePath, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private JsonObject SerializeFields(TSettings settings)
    {
        return JsonSerializer.SerializeToNode(settings, typeInfo)!.AsObject();
    }

    // An equal field can have a value that only a later version knows
    private static void ReplaceFields(JsonObject fields, JsonObject savedFields, JsonObject changedFields)
    {
        foreach (var (name, value) in changedFields)
        {
            if (!fields.ContainsKey(name) || !JsonNode.DeepEquals(value, savedFields[name]))
            {
                fields[name] = value?.DeepClone();
            }
        }
    }

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be parsed; the window replaces the file")]
    private static partial void LogDamaged(ILogger logger, Exception exception, string filePath);

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be read; the defaults apply until the next change of a setting")]
    private static partial void LogReadFailed(ILogger logger, Exception exception, string filePath);

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be observed; the next change of a setting applies the changes of another process")]
    private static partial void LogWatchFailed(ILogger logger, Exception exception, string filePath);

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be read after a change; the previous values apply")]
    private static partial void LogReadChangesFailed(ILogger logger, Exception exception, string filePath);

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be written; the next change of a setting writes them again")]
    private static partial void LogWriteFailed(ILogger logger, Exception exception, string filePath);
}

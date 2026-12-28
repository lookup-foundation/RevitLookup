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

using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Tools;
using RevitLookup.Desktop.RevitIni.Defaults;
using RevitLookup.Desktop.RevitIni.Format;

namespace RevitLookup.Desktop.RevitIni;

/// <summary>
///     Represents <c>Revit.ini</c> with the changes of this session.
/// </summary>
/// <param name="tools">The contract that returns the paths.</param>
/// <param name="timeProvider">The clock of the copies.</param>
/// <param name="logger">The logger of the changes.</param>
/// <remarks>
///     <para>All windows show the same instance. The user interface thread reads and changes it.</para>
///     <para>Each change reads the file again. The changes of Revit and of other programs remain in the file.</para>
/// </remarks>
internal sealed partial class RevitIniEditor(ITools tools, TimeProvider timeProvider, ILogger<RevitIniEditor> logger)
{
    private readonly Dictionary<EntryKey, IniEntry?> _originalEntries = [];
    private readonly Dictionary<EntryKey, EntryKey> _originalKeys = [];
    private IReadOnlyDictionary<EntryKey, string> _defaultValues = new Dictionary<EntryKey, string>();
    private IniDocument _document = IniDocument.Empty;
    private IniFile? _file;
    private Task? _loading;

    // Null after a change of another program, which an exact copy of the original document loses
    private IniDocument? _originalDocument;

    /// <summary>
    ///     An event that is raised after a change of the entries.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>
    ///     Gets the path of the file, or an empty string before the end of the loading.
    /// </summary>
    public string FilePath => _file?.Path ?? string.Empty;

    /// <summary>
    ///     Gets a value indicating whether the folder contains a copy of the file from the time before the first change.
    /// </summary>
    public bool HasBackup { get; private set; }

    /// <summary>
    ///     Gets the number of the entries that differ from the state before the session.
    /// </summary>
    /// <remarks>An entry with another section or name counts once.</remarks>
    public int ChangeCount => _originalEntries.Keys.Count(IsChanged) - _originalKeys.Count(key => IsChanged(key.Key) && IsChanged(key.Value));

    /// <summary>
    ///     Finds the file and reads the default values.
    /// </summary>
    /// <returns>A task that represents the asynchronous load operation.</returns>
    /// <remarks>The next calls return the same task.</remarks>
    public Task LoadAsync()
    {
        return _loading ??= LoadFilesAsync();
    }

    /// <summary>
    ///     Reads the changes of other programs.
    /// </summary>
    /// <exception cref="IniFileException">The file is not available.</exception>
    public void Refresh()
    {
        if (ReadFile())
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    ///     Returns the entries of the file and the entries that have only a default value.
    /// </summary>
    /// <returns>The entries by their section and name.</returns>
    public IReadOnlyDictionary<EntryKey, SettingState> GetEntries()
    {
        return _document.Entries.Keys
            .Union(_defaultValues.Keys)
            .ToDictionary(static key => key, GetEntry);
    }

    /// <summary>
    ///     Checks whether the table contains an entry.
    /// </summary>
    /// <param name="key">The section and the name.</param>
    /// <returns><see langword="true" /> if the file contains the entry or the entry has a default value; otherwise, <see langword="false" />.</returns>
    public bool Contains(EntryKey key)
    {
        return _document.Entries.ContainsKey(key) || _defaultValues.ContainsKey(key);
    }

    /// <summary>
    ///     Adds or changes entries.
    /// </summary>
    /// <param name="entries">The entries.</param>
    /// <exception cref="IniFileException">The file is not available.</exception>
    public void Set(params IReadOnlyCollection<IniEntry> entries)
    {
        Change([..entries.Select(static entry => entry.Key)], document => entries.Aggregate(document, static (current, entry) => current.Set(entry)));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Removes entries.
    /// </summary>
    /// <param name="keys">The sections and the names.</param>
    /// <exception cref="IniFileException">The file is not available.</exception>
    public void Remove(IReadOnlyCollection<EntryKey> keys)
    {
        Change(keys, document => keys.Aggregate(document, static (current, key) => current.Remove(key)));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Replaces the section, the name, and the value of an entry.
    /// </summary>
    /// <param name="key">The current section and name.</param>
    /// <param name="entry">The changed entry.</param>
    /// <exception cref="IniFileException">The file is not available.</exception>
    public void Replace(EntryKey key, IniEntry entry)
    {
        Change([key, entry.Key], document => document.Remove(key).Set(entry));

        var originalKey = _originalKeys.Remove(key, out var previousKey) ? previousKey : key;
        if (originalKey != entry.Key)
        {
            _originalKeys[entry.Key] = originalKey;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Returns every change of the session.
    /// </summary>
    /// <exception cref="IniFileException">The file is not available.</exception>
    /// <remarks>The changes of other programs remain in the file.</remarks>
    public void Undo()
    {
        ReadFile();

        var document = _originalDocument ?? _originalEntries.Aggregate(_document, static (current, original) => original.Value is { } entry ? current.Set(entry) : current.Remove(original.Key));
        _file!.Write(document, backupPath: null);

        _document = document;
        _originalDocument = null;
        _originalEntries.Clear();
        _originalKeys.Clear();

        LogUndone(logger);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private async Task LoadFilesAsync()
    {
        var configuration = await tools.GetConfigurationAsync(CancellationToken.None);
        _file = new IniFile(configuration.Path);

        try
        {
            ReadFile();
        }
        catch (IniFileException exception)
        {
            LogReadFailed(logger, exception);
        }

        var document = _document;
        _defaultValues = await Task.Run(() => DefaultValues.Read(configuration, document, logger));
    }

    private bool ReadFile()
    {
        var document = _file!.Read();
        if (document.HasSameContent(_document))
        {
            return false;
        }

        _document = document;
        _originalDocument = null;

        return true;
    }

    private void Change(IReadOnlyCollection<EntryKey> keys, Func<IniDocument, IniDocument> change)
    {
        ReadFile();

        var previousDocument = _document;
        var document = change(previousDocument);
        if (document.HasSameContent(previousDocument))
        {
            return;
        }

        Write(document);
        if (_originalEntries.Count == 0)
        {
            _originalDocument = previousDocument;
        }

        foreach (var key in keys)
        {
            _originalEntries.TryAdd(key, previousDocument.Entries.GetValueOrDefault(key));
        }
    }

    private void Write(IniDocument document)
    {
        var backupPath = HasBackup ? null : Path.Combine(Path.GetDirectoryName(FilePath)!, $"Revit_RevitLookupBackup_{timeProvider.GetLocalNow():yyyyMMddHHmmss}.ini");

        _file!.Write(document, backupPath);
        _document = document;

        if (backupPath is not null)
        {
            HasBackup = true;
            LogCopied(logger, backupPath);
        }
    }

    private SettingState GetEntry(EntryKey key)
    {
        var entry = _document.Entries.GetValueOrDefault(key);
        var defaultValue = _defaultValues.GetValueOrDefault(key);

        return new SettingState(entry?.Key ?? key, entry?.Value ?? defaultValue ?? string.Empty)
        {
            DefaultValue = defaultValue,
            IsEnabled = entry is { IsEnabled: true },
            IsInFile = entry is not null,
            Note = GetNote(key, entry, defaultValue)
        };
    }

    private string? GetNote(EntryKey key, IniEntry? entry, string? defaultValue)
    {
        if (!IsChanged(key) || _originalKeys.ContainsValue(key))
        {
            return null;
        }

        if (_originalKeys.TryGetValue(key, out var originalKey))
        {
            return $"was {originalKey.Section}, {originalKey.Name}";
        }

        var original = _originalEntries[key];
        if (original is null && defaultValue is null)
        {
            return "new";
        }

        var originalValue = original?.Value ?? defaultValue;
        if (originalValue != (entry?.Value ?? defaultValue))
        {
            return originalValue is "" ? "was empty" : $"was {originalValue}";
        }

        return original is { IsEnabled: true } ? "was on" : "was off";
    }

    private bool IsChanged(EntryKey key)
    {
        return _originalEntries.TryGetValue(key, out var original) && _document.Entries.GetValueOrDefault(key) != original;
    }

    [LoggerMessage(LogLevel.Information, "The copy {FilePath} contains Revit.ini before the first change")]
    private static partial void LogCopied(ILogger logger, string filePath);

    [LoggerMessage(LogLevel.Information, "Revit.ini has the entries of the time before the session")]
    private static partial void LogUndone(ILogger logger);

    [LoggerMessage(LogLevel.Warning, "Revit.ini could not be read")]
    private static partial void LogReadFailed(ILogger logger, Exception exception);
}

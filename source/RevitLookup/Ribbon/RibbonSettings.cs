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

using System.IO;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace RevitLookup.Ribbon;

/// <summary>
///     Represents the settings of the ribbon in the file that the window writes.
/// </summary>
internal sealed partial class RibbonSettings : IDisposable
{
    private const string ModifyTabButtonName = "hasModifyTabButton";

    private readonly string _filePath;
    private readonly ILogger _logger;
    private readonly FileSystemWatcher? _watcher;

    private volatile bool _hasModifyTabButton;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RibbonSettings" /> class.
    /// </summary>
    /// <param name="filePath">The path of the file with the settings of the page General.</param>
    /// <param name="logger">The logger of the failures.</param>
    /// <remarks>The constructor creates the folder of the file, because Windows reports the changes of an existing folder.</remarks>
    public RibbonSettings(string filePath, ILogger logger)
    {
        _filePath = filePath;
        _logger = logger;

        try
        {
            var directory = Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

            // The window writes a temporary file and gives it the name of the settings
            _watcher = new FileSystemWatcher(directory.FullName, Path.GetFileName(filePath));
            _watcher.Created += OnWatcherFileChanged;
            _watcher.Changed += OnWatcherFileChanged;
            _watcher.Renamed += OnWatcherFileChanged;
            _watcher.EnableRaisingEvents = true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogWatchFailed(exception, filePath);
        }

        _hasModifyTabButton = ReadHasModifyTabButton() ?? false;
    }

    /// <summary>
    ///     An event that is raised after a change of the settings.
    /// </summary>
    /// <remarks>The thread pool raises the event.</remarks>
    public event EventHandler? Changed;

    /// <summary>
    ///     Gets a value indicating whether the tab Modify has the button Inspect Selection.
    /// </summary>
    /// <value>Defaults to <see langword="false" />.</value>
    /// <remarks>If the file is missing or damaged, the property returns the last value.</remarks>
    public bool HasModifyTabButton => _hasModifyTabButton;

    /// <inheritdoc />
    public void Dispose()
    {
        _watcher?.Dispose();
    }

    private void OnWatcherFileChanged(object sender, FileSystemEventArgs eventArgs)
    {
        if (ReadHasModifyTabButton() is { } hasModifyTabButton && hasModifyTabButton != _hasModifyTabButton)
        {
            _hasModifyTabButton = hasModifyTabButton;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool? ReadHasModifyTabButton()
    {
        try
        {
            // The window can replace the file during the read
            using var stream = new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var settings = JsonDocument.Parse(stream);

            return settings.RootElement.ValueKind is JsonValueKind.Object && settings.RootElement.TryGetProperty(ModifyTabButtonName, out var value) && value.ValueKind is JsonValueKind.True;
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            LogReadFailed(exception, _filePath);

            return null;
        }
    }

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be observed; their changes apply after a restart of Revit")]
    private partial void LogWatchFailed(Exception exception, string filePath);

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be read; the last values apply")]
    private partial void LogReadFailed(Exception exception, string filePath);
}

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
using RevitLookup.Updates.Releases;

namespace RevitLookup.Updates.Installation;

/// <summary>
///     Represents the folder with the downloaded installer and the state of the update.
/// </summary>
/// <param name="folder">The path of the folder. The first write creates it.</param>
/// <param name="logger">The logger of the rejected reads and writes.</param>
public sealed partial class UpdateStore(string folder, ILogger logger)
{
    /// <summary>
    ///     The extension of an incomplete download.
    /// </summary>
    public const string PartialExtension = ".partial";

    private const string RecordFileName = "update.json";
    private const string ResultFileName = "result.json";
    private const string PackagePattern = "*.msi";

    /// <summary>
    ///     Gets the path of the folder.
    /// </summary>
    public string Folder => folder;

    /// <summary>
    ///     Gets the path of an installer after the download.
    /// </summary>
    /// <param name="file">The published file.</param>
    /// <returns>The path in the folder.</returns>
    public string GetPackagePath(PublishedFile file)
    {
        return Path.Combine(folder, Path.GetFileName(file.Name));
    }

    /// <summary>
    ///     Reads the state of the update.
    /// </summary>
    /// <returns>The state, or an empty state if the file is missing or damaged.</returns>
    internal UpdateRecord ReadRecord()
    {
        return Read(RecordFileName, UpdateJsonContext.Default.UpdateRecord) ?? new UpdateRecord();
    }

    /// <summary>
    ///     Writes the state of the update.
    /// </summary>
    /// <param name="record">The new state.</param>
    /// <remarks>If the operating system rejects the write, the log contains the cause, and the next background process continues the previous state.</remarks>
    internal void WriteRecord(UpdateRecord record)
    {
        Write(RecordFileName, record, UpdateJsonContext.Default.UpdateRecord);
    }

    /// <summary>
    ///     Reads the result of the last installation and deletes it.
    /// </summary>
    /// <returns>The result, or <see langword="null" /> if the updater wrote none.</returns>
    public InstallationResult? TakeResult()
    {
        var result = Read(ResultFileName, UpdateJsonContext.Default.InstallationResult);
        Delete(ResultFileName);

        return result;
    }

    /// <summary>
    ///     Writes the result of an installation.
    /// </summary>
    /// <param name="result">The result.</param>
    public void WriteResult(InstallationResult result)
    {
        Write(ResultFileName, result, UpdateJsonContext.Default.InstallationResult);
    }

    /// <summary>
    ///     Deletes the downloaded installers.
    /// </summary>
    public void DeletePackages()
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        try
        {
            foreach (var pattern in (string[])[PackagePattern, PackagePattern + PartialExtension])
            {
                foreach (var path in Directory.GetFiles(folder, pattern))
                {
                    Delete(Path.GetFileName(path));
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogDeleteFailed(PackagePattern, exception);
        }
    }

    private T? Read<T>(string fileName, JsonTypeInfo<T> typeInfo) where T : class
    {
        var path = Path.Combine(folder, fileName);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(File.ReadAllBytes(path), typeInfo);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            LogFileUnreadable(fileName, exception);

            return null;
        }
    }

    private void Write<T>(string fileName, T value, JsonTypeInfo<T> typeInfo)
    {
        var path = Path.Combine(folder, fileName);
        var temporaryPath = $"{path}.tmp";

        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(temporaryPath, JsonSerializer.SerializeToUtf8Bytes(value, typeInfo));
            File.Move(temporaryPath, path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogWriteFailed(fileName, exception);
        }
    }

    private void Delete(string fileName)
    {
        try
        {
            File.Delete(Path.Combine(folder, fileName));
        }
        catch (DirectoryNotFoundException)
        {
            // The first write creates the folder
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogDeleteFailed(fileName, exception);
        }
    }

    [LoggerMessage(LogLevel.Warning, "Update file {FileName} could not be read; it counts as missing")]
    private partial void LogFileUnreadable(string fileName, Exception exception);

    [LoggerMessage(LogLevel.Warning, "Update file {FileName} could not be written; its previous content applies")]
    private partial void LogWriteFailed(string fileName, Exception exception);

    [LoggerMessage(LogLevel.Warning, "Update file {FileName} could not be deleted; it remains in the folder")]
    private partial void LogDeleteFailed(string fileName, Exception exception);
}

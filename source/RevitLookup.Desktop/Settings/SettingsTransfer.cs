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

using System.Text.Json.Nodes;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RevitLookup.Desktop.Geometry.Styles;
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Desktop.Settings;

/// <summary>
///     Creates the settings of a version of Revit at its first start.
/// </summary>
/// <param name="productFolder">The folder of the product.</param>
/// <param name="session">The session with the version of Revit.</param>
/// <param name="logger">The logger of the source and the failures.</param>
/// <remarks>
///     The transfer copies the settings with the latest change from another version of Revit. If two times are equal, the later version of Revit is the source. If no version has settings, the defaults apply.
///     The time of a change is the latest write time of the files with the general settings, the settings of the shapes, and the filter of the members.
///     A version with the file <see cref="GeneralSettings.FileName" /> has its settings. The transfer creates this file last, also for the defaults.
/// </remarks>
internal sealed partial class SettingsTransfer(IOptions<ProductFolderOptions> productFolder, RevitSession session, ILogger<SettingsTransfer> logger) : IHostedService
{
    private static readonly string[] ComparedFileNames = [GeneralSettings.FileName, GeometrySettings.FileName, MemberListSettings.FileName];

    /// <inheritdoc />
    /// <remarks>If the file system refuses the transfer, the window starts with the defaults. The next start repeats the transfer.</remarks>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            Transfer();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogTransferFailed(logger, exception, session.RevitVersion);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private void Transfer()
    {
        var targetPath = productFolder.Value.GetSettingsPath(session.RevitVersion);
        if (HasSettings(targetPath))
        {
            return;
        }

        Directory.CreateDirectory(targetPath);
        if (FindLatestSettings() is { } sourcePath)
        {
            LogTransfer(logger, session.RevitVersion, sourcePath);
            Copy(sourcePath, targetPath);
        }
        else
        {
            JsonObjectFile.Write(Path.Combine(targetPath, GeneralSettings.FileName), new JsonObject());
        }
    }

    private static bool HasSettings(string folderPath)
    {
        return File.Exists(Path.Combine(folderPath, GeneralSettings.FileName));
    }

    private string? FindLatestSettings()
    {
        return Directory.EnumerateDirectories(productFolder.Value.RoamingDataPath)
            .Select(versionPath => productFolder.Value.GetSettingsPath(Path.GetFileName(versionPath)))
            .Where(HasSettings)
            .OrderByDescending(GetChangeTime)
            .ThenByDescending(static folderPath => folderPath, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    private static DateTime GetChangeTime(string folderPath)
    {
        // The time of a missing file is in the year 1601
        return ComparedFileNames.Max(fileName => File.GetLastWriteTimeUtc(Path.Combine(folderPath, fileName)));
    }

    private static void Copy(string sourcePath, string targetPath)
    {
        foreach (var sourceFilePath in Directory.EnumerateFiles(sourcePath, "*.json").OrderBy(static filePath => Path.GetFileName(filePath) is GeneralSettings.FileName))
        {
            var targetFilePath = Path.Combine(targetPath, Path.GetFileName(sourceFilePath));
            if (File.Exists(targetFilePath))
            {
                continue;
            }

            AtomicFile.Replace(targetFilePath, temporaryPath => File.Copy(sourceFilePath, temporaryPath, overwrite: true));
        }
    }

    [LoggerMessage(LogLevel.Information, "Creating the settings of Revit {RevitVersion} from {SourcePath}")]
    private static partial void LogTransfer(ILogger logger, string revitVersion, string sourcePath);

    [LoggerMessage(LogLevel.Warning, "Settings of Revit {RevitVersion} could not be created; the next start repeats the transfer")]
    private static partial void LogTransferFailed(ILogger logger, Exception exception, string revitVersion);
}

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

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings.General;
using RevitLookup.Desktop.Windows.Placement;

namespace RevitLookup.Desktop.Settings.Transfer;

/// <summary>
///     Creates the settings of a version of Revit at its first start.
/// </summary>
/// <param name="folders">The folders of the user.</param>
/// <param name="session">The session with the version of Revit.</param>
/// <param name="logger">The logger of the source and the failures.</param>
/// <remarks>
///     The settings come from the first source that exists:
///     <list type="number">
///         <item>
///             <description>The settings of RevitLookup with WPF windows for the same version.</description>
///         </item>
///         <item>
///             <description>The settings for the newest earlier version.</description>
///         </item>
///         <item>
///             <description>The settings of RevitLookup with WPF windows for the newest earlier version.</description>
///         </item>
///         <item>
///             <description>The defaults.</description>
///         </item>
///     </list>
///     A version with the file <see cref="GeneralSettings.FileName" /> has its settings. The transfer writes this file last, also with the defaults, and never changes the files of a source.
/// </remarks>
internal sealed partial class SettingsTransfer(ProductFolders folders, RevitSession session, ILogger<SettingsTransfer> logger) : IHostedService
{
    private const string WpfApplicationFileName = "Application.json";
    private const string WpfVisualizationFileName = "Visualization.json";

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
        var targetPath = ProductFolders.GetSettingsPath(folders.RoamingPath, session.RevitVersion);
        if (HasSettings(targetPath))
        {
            return;
        }

        var wpfPath = ProductFolders.GetSettingsPath(folders.WpfPath, session.RevitVersion);
        if (HasWpfSettings(wpfPath))
        {
            Convert(wpfPath, targetPath);
        }
        else if (FindEarlierSettings(folders.RoamingPath, HasSettings) is { } earlierPath)
        {
            Copy(earlierPath, targetPath);
        }
        else if (FindEarlierSettings(folders.WpfPath, HasWpfSettings) is { } earlierWpfPath)
        {
            Convert(earlierWpfPath, targetPath);
        }
        else
        {
            Create(targetPath, GeneralSettings.FileName, new GeneralSettings(), SettingsJsonContext.Default.GeneralSettings);
        }
    }

    private static bool HasSettings(string path)
    {
        return File.Exists(Path.Combine(path, GeneralSettings.FileName));
    }

    private static bool HasWpfSettings(string path)
    {
        return File.Exists(Path.Combine(path, WpfApplicationFileName)) || File.Exists(Path.Combine(path, WpfVisualizationFileName));
    }

    private string? FindEarlierSettings(string rootPath, Func<string, bool> hasSettings)
    {
        if (!Directory.Exists(rootPath) || ParseVersion(session.RevitVersion) is not { } currentVersion)
        {
            return null;
        }

        return Directory.EnumerateDirectories(rootPath)
            .Select(static path => ParseVersion(Path.GetFileName(path)))
            .Where(version => version < currentVersion)
            .OrderDescending()
            .Select(version => ProductFolders.GetSettingsPath(rootPath, version!.Value.ToString(CultureInfo.InvariantCulture)))
            .FirstOrDefault(hasSettings);
    }

    private static int? ParseVersion(string name)
    {
        return int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var version) ? version : null;
    }

    private void Convert(string sourcePath, string targetPath)
    {
        LogTransfer(logger, session.RevitVersion, sourcePath);

        var application = WpfSettingsFile.Read(Path.Combine(sourcePath, WpfApplicationFileName), logger);
        var visualization = WpfSettingsFile.Read(Path.Combine(sourcePath, WpfVisualizationFileName), logger);
        var generalSettings = WpfSettingsConverter.ConvertGeneral(application);

        if (generalSettings.IsWindowSizeRemembered && WpfSettingsConverter.ConvertPlacement(application) is { } placement)
        {
            Create(targetPath, WindowPlacement.FileName, placement, SettingsJsonContext.Default.WindowPlacement);
        }

        Create(targetPath, GeometrySettings.FileName, WpfSettingsConverter.ConvertGeometry(visualization), SettingsJsonContext.Default.GeometrySettings);
        Create(targetPath, GeneralSettings.FileName, generalSettings, SettingsJsonContext.Default.GeneralSettings);
    }

    private void Copy(string sourcePath, string targetPath)
    {
        LogTransfer(logger, session.RevitVersion, sourcePath);

        foreach (var filePath in Directory.EnumerateFiles(sourcePath, "*.json"))
        {
            var fileName = Path.GetFileName(filePath);
            if (fileName is not GeneralSettings.FileName && ReadFields(filePath) is { } fields)
            {
                Create(targetPath, fileName, fields);
            }
        }

        if (ReadFields(Path.Combine(sourcePath, GeneralSettings.FileName)) is { } generalFields)
        {
            Create(targetPath, GeneralSettings.FileName, generalFields);
        }
        else
        {
            Create(targetPath, GeneralSettings.FileName, new GeneralSettings(), SettingsJsonContext.Default.GeneralSettings);
        }
    }

    private JsonObject? ReadFields(string filePath)
    {
        try
        {
            return JsonObjectFile.Read(filePath);
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            LogCopyFailed(logger, exception, filePath);

            return null;
        }
    }

    private static void Create<TSettings>(string folderPath, string fileName, TSettings settings, JsonTypeInfo<TSettings> typeInfo)
    {
        Create(folderPath, fileName, JsonSerializer.SerializeToNode(settings, typeInfo)!.AsObject());
    }

    private static void Create(string folderPath, string fileName, JsonObject fields)
    {
        var filePath = Path.Combine(folderPath, fileName);
        try
        {
            JsonObjectFile.Write(filePath, fields, overwrite: false);
        }
        catch (IOException) when (File.Exists(filePath))
        {
            // The window process of another Revit, or a transfer that didn't complete, created the file
        }
    }

    [LoggerMessage(LogLevel.Information, "Creating the settings of Revit {RevitVersion} from {SourcePath}")]
    private static partial void LogTransfer(ILogger logger, string revitVersion, string sourcePath);

    [LoggerMessage(LogLevel.Warning, "Settings of Revit {RevitVersion} could not be created; the next start repeats the transfer")]
    private static partial void LogTransferFailed(ILogger logger, Exception exception, string revitVersion);

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be copied; the defaults replace them")]
    private static partial void LogCopyFailed(ILogger logger, Exception exception, string filePath);
}

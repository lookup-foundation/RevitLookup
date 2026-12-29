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
using RevitLookup.Desktop.Inspector.Members;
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
///     The settings come from this window for another version of Revit. If no version has them, they come from RevitLookup with WPF windows for any version.
///     The source with the latest change precedes the other ones. If two times are equal, the later version of Revit is the source.
///     The time of a change is the latest write time of the files with the general settings, the looks of the shapes, and the filter of the members.
///     If one of these files is damaged, the source with the next latest change follows. If each source has a damaged file, the readable values of the first source and the defaults apply.
///     A version with the file <see cref="GeneralSettings.FileName" /> has its settings. The transfer writes this file last, also with the defaults, and never changes the files of a source.
/// </remarks>
internal sealed partial class SettingsTransfer(ProductFolders folders, RevitSession session, ILogger<SettingsTransfer> logger) : IHostedService
{
    private static readonly string[] WpfFileNames = [WpfSettingsFile.ApplicationFileName, WpfSettingsFile.EngineFileName, WpfSettingsFile.VisualizationFileName];

    private static readonly Dictionary<string, JsonTypeInfo> TypeInfos = new()
    {
        [GeneralSettings.FileName] = SettingsJsonContext.Default.GeneralSettings,
        [GeometrySettings.FileName] = SettingsJsonContext.Default.GeometrySettings,
        [MemberListSettings.FileName] = SettingsJsonContext.Default.MemberListSettings
    };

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

        var content = ReadLatestContent();
        if (content is not null)
        {
            LogTransfer(logger, session.RevitVersion, content.SourcePath);
        }

        Write(targetPath, content?.Files ?? new Dictionary<string, JsonObject>());
    }

    private SettingsContent? ReadLatestContent()
    {
        SettingsContent? damagedContent = null;
        foreach (var source in FindSources())
        {
            var content = source.IsWpf ? Convert(source.FolderPath) : Copy(source.FolderPath);
            if (!content.IsDamaged)
            {
                return content;
            }

            damagedContent ??= content;
        }

        return damagedContent;
    }

    private static bool HasSettings(string folderPath)
    {
        return File.Exists(Path.Combine(folderPath, GeneralSettings.FileName));
    }

    private static bool HasWpfSettings(string folderPath)
    {
        return WpfFileNames.Any(fileName => File.Exists(Path.Combine(folderPath, fileName)));
    }

    private IEnumerable<SettingsSource> FindSources()
    {
        var sources = FindFolders(folders.RoamingPath)
            .Where(static folder => HasSettings(folder.Path))
            .Select(static folder => new SettingsSource(folder.Path, folder.RevitVersion, IsWpf: false, GetChangeTime(folder.Path, TypeInfos.Keys)));

        var wpfSources = FindFolders(folders.WpfPath)
            .Where(static folder => HasWpfSettings(folder.Path))
            .Select(static folder => new SettingsSource(folder.Path, folder.RevitVersion, IsWpf: true, GetChangeTime(folder.Path, WpfFileNames)));

        // RevitLookup with WPF windows writes its files each time Revit closes, also without a change
        return sources
            .Concat(wpfSources)
            .OrderBy(static source => source.IsWpf)
            .ThenByDescending(static source => source.ChangeTime)
            .ThenByDescending(static source => source.RevitVersion);
    }

    private static IEnumerable<(string Path, int RevitVersion)> FindFolders(string rootPath)
    {
        if (!Directory.Exists(rootPath))
        {
            yield break;
        }

        foreach (var versionPath in Directory.EnumerateDirectories(rootPath))
        {
            var name = Path.GetFileName(versionPath);
            if (int.TryParse(name, NumberStyles.None, CultureInfo.InvariantCulture, out var version))
            {
                yield return (ProductFolders.GetSettingsPath(rootPath, name), version);
            }
        }
    }

    private static DateTime GetChangeTime(string folderPath, IEnumerable<string> fileNames)
    {
        // The time of a missing file is in the year 1601
        return fileNames.Max(fileName => File.GetLastWriteTimeUtc(Path.Combine(folderPath, fileName)));
    }

    private SettingsContent Convert(string folderPath)
    {
        var application = WpfSettingsFile.Read(Path.Combine(folderPath, WpfSettingsFile.ApplicationFileName), logger);
        var engine = WpfSettingsFile.Read(Path.Combine(folderPath, WpfSettingsFile.EngineFileName), logger);
        var visualization = WpfSettingsFile.Read(Path.Combine(folderPath, WpfSettingsFile.VisualizationFileName), logger);
        var generalSettings = WpfSettingsConverter.ConvertGeneral(application);

        var files = new Dictionary<string, JsonObject>
        {
            [GeneralSettings.FileName] = Serialize(generalSettings, SettingsJsonContext.Default.GeneralSettings),
            [GeometrySettings.FileName] = Serialize(WpfSettingsConverter.ConvertGeometry(visualization), SettingsJsonContext.Default.GeometrySettings),
            [MemberListSettings.FileName] = Serialize(WpfSettingsConverter.ConvertMemberList(engine), SettingsJsonContext.Default.MemberListSettings)
        };

        if (generalSettings.IsWindowSizeRemembered && WpfSettingsConverter.ConvertPlacement(application) is { } placement)
        {
            files[WindowPlacement.FileName] = Serialize(placement, SettingsJsonContext.Default.WindowPlacement);
        }

        return new SettingsContent(folderPath, files, application.IsDamaged || engine.IsDamaged || visualization.IsDamaged);
    }

    private SettingsContent Copy(string folderPath)
    {
        var files = new Dictionary<string, JsonObject>();
        var isDamaged = false;

        foreach (var filePath in Directory.EnumerateFiles(folderPath, "*.json"))
        {
            var fileName = Path.GetFileName(filePath);
            var typeInfo = TypeInfos.GetValueOrDefault(fileName);

            if (ReadFields(filePath, typeInfo) is { } fields)
            {
                files[fileName] = fields;
            }
            else if (typeInfo is not null)
            {
                isDamaged = true;
            }
        }

        return new SettingsContent(folderPath, files, isDamaged);
    }

    private JsonObject? ReadFields(string filePath, JsonTypeInfo? typeInfo)
    {
        try
        {
            var fields = JsonObjectFile.Read(filePath);
            if (typeInfo is not null)
            {
                _ = fields.Deserialize(typeInfo);
            }

            return fields;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            LogCopyFailed(logger, exception, filePath);

            return null;
        }
    }

    private static void Write(string targetPath, IReadOnlyDictionary<string, JsonObject> files)
    {
        foreach (var (fileName, fields) in files)
        {
            if (fileName is not GeneralSettings.FileName)
            {
                Create(targetPath, fileName, fields);
            }
        }

        Create(targetPath, GeneralSettings.FileName, files.GetValueOrDefault(GeneralSettings.FileName) ?? Serialize(new GeneralSettings(), SettingsJsonContext.Default.GeneralSettings));
    }

    private static JsonObject Serialize<TSettings>(TSettings settings, JsonTypeInfo<TSettings> typeInfo)
    {
        return JsonSerializer.SerializeToNode(settings, typeInfo)!.AsObject();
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

    [LoggerMessage(LogLevel.Warning, "Settings {FilePath} could not be copied")]
    private static partial void LogCopyFailed(ILogger logger, Exception exception, string filePath);

    /// <summary>
    ///     Represents a folder with the settings of one version of Revit.
    /// </summary>
    /// <param name="FolderPath">The path of the folder.</param>
    /// <param name="RevitVersion">The year in the name of the version.</param>
    /// <param name="IsWpf">A value indicating whether the folder belongs to RevitLookup with WPF windows.</param>
    /// <param name="ChangeTime">The time of the last change in UTC.</param>
    private sealed record SettingsSource(string FolderPath, int RevitVersion, bool IsWpf, DateTime ChangeTime);

    /// <summary>
    ///     Represents the files that the transfer creates from a source.
    /// </summary>
    /// <param name="SourcePath">The path of the source.</param>
    /// <param name="Files">The content of the files by their names.</param>
    /// <param name="IsDamaged">A value indicating whether a file that determines the time of a change could not be read completely.</param>
    private sealed record SettingsContent(string SourcePath, IReadOnlyDictionary<string, JsonObject> Files, bool IsDamaged);
}

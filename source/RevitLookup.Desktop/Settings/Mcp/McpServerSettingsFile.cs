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
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Mcp;

namespace RevitLookup.Desktop.Settings.Mcp;

/// <summary>
///     Represents the settings file of the MCP server for all versions of Revit.
/// </summary>
/// <param name="folders">The folders of the product.</param>
/// <param name="logger">The logger of the failed changes.</param>
internal sealed partial class McpServerSettingsFile(ProductFolders folders, ILogger<McpServerSettingsFile> logger)
{
    private readonly string _path = Path.Combine(folders.RoamingPath, McpServerSettings.FileName);

    /// <summary>
    ///     Reads the names of the tools that an AI client can't use.
    /// </summary>
    /// <returns>The names. For a damaged or unavailable file, the list contains the tools that change the model.</returns>
    public IReadOnlyList<string> ReadDisabledTools()
    {
        return McpServerSettings.Read(_path).DisabledTools;
    }

    /// <summary>
    ///     Turns a tool on or off.
    /// </summary>
    /// <param name="toolName">The name of the tool.</param>
    /// <param name="isEnabled"><see langword="true" /> to turn on the tool; otherwise, <see langword="false" />.</param>
    /// <exception cref="IOException">The file is open in another program, or the disk is full.</exception>
    /// <exception cref="UnauthorizedAccessException">The access to the file is denied.</exception>
    /// <remarks>The method also corrects a damaged file.</remarks>
    public void SetEnabled(string toolName, bool isEnabled)
    {
        try
        {
            // A window of another version of Revit changes the same file
            var settings = ReadForChange();
            var disabledTools = settings.DisabledTools.Where(name => name != toolName);
            var changedSettings = settings with { DisabledTools = isEnabled ? [..disabledTools] : [..disabledTools, toolName] };

            JsonObjectFile.Write(_path, JsonSerializer.SerializeToNode(changedSettings, SettingsJsonContext.Default.McpServerSettings)!.AsObject(), overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogWriteFailed(logger, exception, toolName, _path);
            throw;
        }
    }

    // The choices in an unavailable file are unknown, therefore only a missing and a damaged file have a replacement
    private McpServerSettings ReadForChange()
    {
        try
        {
            return JsonObjectFile.Read(_path).Deserialize(SettingsJsonContext.Default.McpServerSettings)!;
        }
        catch (Exception exception) when (exception is JsonException or FileNotFoundException or DirectoryNotFoundException)
        {
            return McpServerSettings.Read(_path);
        }
    }

    [LoggerMessage(LogLevel.Warning, "The state of the MCP tool {ToolName} could not be written to {FilePath}")]
    private static partial void LogWriteFailed(ILogger logger, Exception exception, string toolName, string filePath);
}

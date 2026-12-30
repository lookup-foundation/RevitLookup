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
using System.Text.Json.Serialization;

namespace RevitLookup.Contracts.Mcp;

/// <summary>
///     Represents the settings of the MCP server for all versions of Revit.
/// </summary>
public sealed record McpServerSettings
{
    /// <summary>
    ///     The name of the file with these settings.
    /// </summary>
    public const string FileName = "McpServer.json";

    private static readonly string[] ChangingTools = ["set", "run"];

    /// <summary>
    ///     Gets or initializes the names of the tools that an AI client can't use.
    /// </summary>
    // ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract
    public IReadOnlyList<string> DisabledTools { get; init => field = value ?? []; } = [];

    /// <summary>
    ///     Gets or initializes the fields of a later version.
    /// </summary>
    [JsonExtensionData]
    public IDictionary<string, JsonElement>? ExtensionData { get; init; }

    /// <summary>
    ///     Reads the settings from a file.
    /// </summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The settings. If the file is missing, they disable no tool. If the file is damaged or unavailable, they disable the tools that change the model.</returns>
    public static McpServerSettings Read(string path)
    {
        try
        {
            // The window can replace the file during the read
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

            return JsonSerializer.Deserialize(stream, McpServerSettingsJsonContext.Default.McpServerSettings) ?? throw new JsonException("The content must be a JSON object.");
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return new McpServerSettings();
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return new McpServerSettings { DisabledTools = ChangingTools };
        }
    }
}

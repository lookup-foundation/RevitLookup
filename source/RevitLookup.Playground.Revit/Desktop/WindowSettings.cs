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
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Playground.Revit.Desktop;

/// <summary>
///     Represents the settings that the window process writes.
/// </summary>
/// <param name="productFolder">The folder with the settings of each version of Revit.</param>
internal sealed class WindowSettings(ProductFolderOptions productFolder)
{
    private const string ThemeField = "theme";
    private const string SystemThemeValue = "system";

    /// <summary>
    ///     Replaces the theme that a developer selected in the window with the option that follows Revit.
    /// </summary>
    /// <remarks>
    ///     The method changes the settings of each version of Revit, because the first start of a version copies the settings of another one.
    ///     The method preserves the write time of a file, because this time determines the version whose settings the window copies.
    ///     The window follows Revit without a file. It also replaces a damaged file with the defaults.
    /// </remarks>
    public void FollowTheme()
    {
        if (!Directory.Exists(productFolder.RoamingDataPath))
        {
            return;
        }

        foreach (var versionPath in Directory.EnumerateDirectories(productFolder.RoamingDataPath))
        {
            ReplaceTheme(Path.Combine(productFolder.GetSettingsPath(Path.GetFileName(versionPath)), "General.json"));
        }
    }

    private static void ReplaceTheme(string path)
    {
        if (ReadFields(path) is not { } fields || JsonNode.DeepEquals(fields[ThemeField], SystemThemeValue))
        {
            return;
        }

        fields[ThemeField] = SystemThemeValue;

        AtomicFile.Replace(path, temporaryPath =>
        {
            File.WriteAllText(temporaryPath, fields.ToJsonString());
            File.SetLastWriteTimeUtc(temporaryPath, File.GetLastWriteTimeUtc(path));
        });
    }

    private static JsonObject? ReadFields(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

            return JsonNode.Parse(stream, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false }) as JsonObject;
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException or JsonException)
        {
            return null;
        }
    }
}

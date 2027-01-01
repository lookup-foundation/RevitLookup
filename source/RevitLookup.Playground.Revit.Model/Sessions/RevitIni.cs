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

using System.Text;

namespace RevitLookup.Playground.Revit.Model.Sessions;

/// <summary>
///     Creates the settings of the emulated Revit and the texts of the files that contain them.
/// </summary>
internal static class RevitIni
{
    /// <summary>
    ///     Creates the settings.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <param name="sharedFolder">The folder of the version for all users.</param>
    /// <returns>The settings in the order of the file.</returns>
    public static IReadOnlyList<SampleSetting> Create(int revitVersion, string sharedFolder)
    {
        var templates = $@"{sharedFolder}\Templates\English";
        var defaultTemplates = string.Join(", ", new[] { "Multi-discipline", "Architectural", "Structural", "Mechanical", "Electrical", "Plumbing" }.Select(discipline => $@"{discipline} Template={templates}\Default-{discipline}.rte"));
        var hasTheme = revitVersion >= RevitFeatures.Theme;

        return
        [
            CreateUnusedSetting("AutoCam", "GlobeInitialVisibility", "0"),
            CreateUnusedSetting("AutoCam", "ShowCompass", "0"),
            CreateUnusedSetting("AutoCam", "ViewCubeOrientation", "TopRight"),
            CreateUnusedSetting("AutoCam", "ViewCubeSize", "0"),
            CreateUnusedSetting("AutoCam", "SteeringWheelsOpacity", "50"),
            CreateSetting("Colors", "BackgroundColor", "0", "16777215"),
            CreateSetting("Colors", "SelectionColor", "15132390", "15132390"),
            CreateUnusedSetting("Colors", "PreselectionColor", "15132390"),
            CreateUnusedSetting("Colors", "AlertColor", "39423"),
            CreateSetting("Directories", "ProjectPath", @"D:\Projects", @"%USERPROFILE%\Documents"),
            CreateSetting("Directories", "DWGExportPath", @"D:\Projects\Export", string.Empty),
            CreateSetting("Directories", "FamilyTemplatePath", $@"{sharedFolder}\Family Templates\English", $@"{sharedFolder}\Family Templates\English"),
            CreateDisabledSetting("Directories", "PointCloudsRootPath", @"\\office\clouds", string.Empty),
            CreateSetting("DirectoriesENU", "DefaultTemplate", defaultTemplates, defaultTemplates),
            CreateSetting("DirectoriesENU", "DataLibraryLocations", $@"Imperial Library={sharedFolder}\Libraries\English-Imperial", $@"Imperial Library={sharedFolder}\Libraries\English-Imperial"),
            CreateSetting("Documentation", "NewsOnStartup", "0", "1"),
            CreateSetting("Documentation", "UseHelpServer", "1", "1"),
            CreateUnusedSetting("Documentation", "HelpFileLocation", string.Empty),
            CreateUnusedSetting("Export", "DWGExportLayersCategories", "exportlayers-dwg-AIA.txt"),
            CreateUnusedSetting("Export", "ExportCoordinateSystemType", "0"),
            CreateSetting("Graphics", "UseGraphicsHardware", "1", "1"),
            CreateSetting("Graphics", "AntiAliasing", "1", "0"),
            CreateSetting("Graphics", "TemporaryDimTextSize", "10", "8"),
            CreateDisabledSetting("Graphics", "EnableWindowDpiScaling", "0", "1"),
            CreateUnusedSetting("Graphics", "AllowNavigationDuringRedraw", "1"),
            CreateUnusedSetting("Graphics", "SimplifyDisplayDuringNavigation", "1"),
            CreateUnusedSetting("Graphics", "AutoHideInCanvasToolbar", "0"),
            CreateUnusedSetting("Journal", "CompressJournals", "0"),
            CreateUnusedSetting("Journal", "JournalFileCount", "10"),
            CreateUnusedSetting("Journal", "DaysToKeep", "10"),
            CreateUnusedSetting("Macros", "SecuritySettings", "2"),
            CreateSetting("Recent File List", "File1", @"D:\Projects\Riverside Library\Riverside Library.rvt", defaultValue: null),
            CreateSetting("Recent File List", "File2", @"D:\Projects\Harbor Office\Harbor Office_Structure.rvt", defaultValue: null),
            CreateSetting("Selection", "AllowPressAndDrag", "0", "1"),
            CreateSetting("Selection", "AllowLinkSelection", "0", "1"),
            CreateSetting("Selection", "AllowUnderlaySelection", "0", "1"),
            CreateUnusedSetting("Selection", "AllowFaceSelection", "1"),
            CreateUnusedSetting("Selection", "AllowPinnedSelection", "1"),
            CreateSetting("Snaps", "LengthIncrements", "1000;100;20;5;", "1000;100;20;5;"),
            CreateSetting("Snaps", "AngularIncrements", "90;45;15;5;1;", "90;45;15;5;1;"),
            CreateUnusedSetting("Spelling", "MainDictionary", "1033"),
            ..hasTheme ? [CreateSetting("UserInterface", "UIThemeSwitch", "1", "0"), CreateSetting("UserInterface", "CanvasTheme", "1", "0")] : Array.Empty<SampleSetting>(),
            CreateUnusedSetting("UserInterface", "DisableCommandTooltips", "0"),
            CreateUnusedSetting("UserInterface", "TabSwitchingAfterSelection", "0"),
            CreateSetting("Windows", "Maximized", "1", defaultValue: null),
            CreateUnusedSetting("Worksharing", "UpdateFrequency", "5")
        ];
    }

    /// <summary>
    ///     Writes the file of the user.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <returns>The text with a comment of an administrator.</returns>
    public static string FormatUserFile(IEnumerable<SampleSetting> settings)
    {
        return Format("; Office standard, version 12", settings.Where(static setting => setting.Value is not null).Select(static setting => (setting.Section, Line: $"{(setting.IsDisabled ? ";" : string.Empty)}{setting.Name}={setting.Value}")));
    }

    /// <summary>
    ///     Writes the file that Revit copies for a new user.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <returns>The text with the default values of the entries in the file of the user.</returns>
    public static string FormatDefaultFile(IEnumerable<SampleSetting> settings)
    {
        return Format(string.Empty, settings.Where(static setting => setting is { Value: not null, DefaultValue: not null }).Select(static setting => (setting.Section, Line: $"{setting.Name}={setting.DefaultValue}")));
    }

    /// <summary>
    ///     Writes the journal of a finished session.
    /// </summary>
    /// <param name="settings">The settings.</param>
    /// <returns>The text with the values that the session used.</returns>
    public static string FormatJournal(IEnumerable<SampleSetting> settings)
    {
        var options = settings.Select(static setting => $" Rvt.Attr.{setting.Section}.{setting.Name}: {(setting is { Value: not null, IsDisabled: false } ? setting.Value : setting.DefaultValue)}");

        return $"""
                ' 0:< Session started
                 Jrn.Command "Ribbon" , "Open an existing project , ID_REVIT_FILE_OPEN"
                  ' [Jrn.SessionOptions]{string.Concat(options)}
                ' 0:< Session finished

                """.ReplaceLineEndings("\r\n");
    }

    private static string Format(string firstLine, IEnumerable<(string Section, string Line)> lines)
    {
        var text = new StringBuilder(firstLine).Append("\r\n");
        foreach (var section in lines.GroupBy(static line => line.Section))
        {
            text.Append($"[{section.Key}]\r\n").AppendJoin("\r\n", section.Select(static line => line.Line)).Append("\r\n");
        }

        return text.ToString();
    }

    private static SampleSetting CreateSetting(string section, string name, string value, string? defaultValue)
    {
        return new SampleSetting(section, name) { Value = value, DefaultValue = defaultValue };
    }

    private static SampleSetting CreateDisabledSetting(string section, string name, string value, string defaultValue)
    {
        return new SampleSetting(section, name) { Value = value, DefaultValue = defaultValue, IsDisabled = true };
    }

    private static SampleSetting CreateUnusedSetting(string section, string name, string defaultValue)
    {
        return new SampleSetting(section, name) { DefaultValue = defaultValue };
    }
}

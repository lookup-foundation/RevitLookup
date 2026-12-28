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

using RevitLookup.Contracts.Tools;

namespace RevitLookup.Playground.Tools;

/// <summary>
///     Creates the contents of <c>Revit.ini</c>.
/// </summary>
internal static class RevitIni
{
    private const int FirstVersionWithTheme = 2024;

    /// <summary>
    ///     The entries that a semicolon disables in the file.
    /// </summary>
    private static readonly HashSet<string> DisabledEntries =
    [
        "ViewCubeSnapAngle", "SteeringWheelsOpacity", "AlertColor", "PointCloudsRootPath", "HelpFileLocation", "ExportIFCCategoryTemplates", "IgnoreUppercase", "DisableCommandTooltips", "TabSwitchingAfterSelection", "DisplayMode", "CentralFileCacheSize"
    ];

    /// <summary>
    ///     Returns the path of the file.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>The path in the profile of the user.</returns>
    public static string GetPath(int revitVersion)
    {
        return $@"C:\Users\architect\AppData\Roaming\Autodesk\Revit\Autodesk Revit {revitVersion}\Revit.ini";
    }

    /// <summary>
    ///     Creates the entries.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>The entries in the order of the file.</returns>
    public static IReadOnlyList<ConfigurationEntry> Create(int revitVersion)
    {
        return GetSections(revitVersion)
            .SelectMany(static section => section.Entries.Select(entry => new ConfigurationEntry { Section = section.Name, Name = entry.Name, Value = entry.Value, DefaultValue = entry.DefaultValue, IsEnabled = !DisabledEntries.Contains(entry.Name) }))
            .ToArray();
    }

    private static IEnumerable<(string Name, (string Name, string Value, string DefaultValue)[] Entries)> GetSections(int revitVersion)
    {
        var sharedFolder = $@"C:\ProgramData\Autodesk\RVT {revitVersion}";

        yield return ("AutoCam", [("GlobeInitialVisibility", "0", "0"), ("ShowCompass", "0", "0"), ("ViewCubeSnapAngle", "5", "5"), ("ViewCubeOrientation", "TopRight", "TopRight"), ("ViewCubeSize", "2", "0"), ("SteeringWheelsOpacity", "50", "50")]);
        yield return ("Colors", [("BackgroundColor", "2171169", "16777215"), ("SelectionColor", "15132390", "15132390"), ("PreselectionColor", "15132390", "15132390"), ("AlertColor", "39423", "39423"), ("SelectionSemitransparent", "1", "1")]);
        yield return ("Directories", [("DefaultTemplate", $@"{sharedFolder}\Templates\English\Default-Multi-discipline.rte", ""), ("FamilyTemplatePath", $@"{sharedFolder}\Family Templates\English", $@"{sharedFolder}\Family Templates\English"), ("ProjectPath", @"D:\Projects", @"C:\Users\architect\Documents"), ("DWGExportPath", @"D:\Projects\Export", ""), ("DWGImportPath", "", ""), ("PointCloudsRootPath", "", "")]);
        yield return ("Documentation", [("NewsOnStartup", "0", "1"), ("HelpFileLocation", "", ""), ("UseHelpServer", "1", "1")]);
        yield return ("Export", [("DWGExportLayersCategories", "exportlayers-dwg-AIA.txt", "exportlayers-dwg-AIA.txt"), ("ExportCoordinateSystemType", "0", "0"), ("ExportIFCCategoryTemplates", "", "")]);
        yield return ("Graphics", [("UseGraphicsHardware", "1", "1"), ("AntiAliasing", "1", "0"), ("EnableWindowDpiScaling", "1", "1"), ("AllowNavigationDuringRedraw", "1", "1"), ("SimplifyDisplayDuringNavigation", "1", "1"), ("TemporaryDimTextSize", "10", "8"), ("AutoHideInCanvasToolbar", "0", "0")]);
        yield return ("Journal", [("CompressJournals", "0", "0"), ("JournalFileCount", "10", "10"), ("DaysToKeep", "10", "10")]);
        yield return ("Keyboard", [("AlternateFont", "", ""), ("AlternatingRowColorEnabled", "1", "1")]);
        yield return ("Macros", [("SecuritySettings", "2", "2"), ("ShowWarning", "1", "1")]);
        yield return ("ProjectBrowser", [("SearchHistoryCount", "10", "10"), ("ShowIcons", "1", "1")]);
        yield return ("Selection", [("AllowPressAndDrag", "0", "1"), ("AllowFaceSelection", "1", "1"), ("AllowLinkSelection", "0", "1"), ("AllowPinnedSelection", "1", "1"), ("AllowUnderlaySelection", "0", "1")]);
        yield return ("Snaps", [("LengthIncrements", "1000;100;20;5;", "1000;100;20;5;"), ("AngularIncrements", "90;45;15;5;1;", "90;45;15;5;1;"), ("SnapToRemoteObjects", "1", "1")]);
        yield return ("Spelling", [("MainDictionary", "1033", "1033"), ("IgnoreUppercase", "1", "1")]);

        if (revitVersion >= FirstVersionWithTheme)
        {
            yield return ("UserInterface", [("UIThemeSwitch", "1", "0"), ("CanvasTheme", "1", "0"), ("RibbonTheme", "1", "0"), ("ShowRecentFiles", "1", "1"), ("DisableCommandTooltips", "0", "0"), ("TabSwitchingAfterSelection", "0", "0")]);
        }
        else
        {
            yield return ("UserInterface", [("ShowRecentFiles", "1", "1"), ("DisableCommandTooltips", "0", "0"), ("TabSwitchingAfterSelection", "0", "0")]);
        }

        yield return ("Windows", [("Maximized", "1", "1"), ("DisplayMode", "0", "0")]);
        yield return ("Worksharing", [("CentralFileCacheSize", "0", "0"), ("UpdateFrequency", "5", "5")]);
    }
}

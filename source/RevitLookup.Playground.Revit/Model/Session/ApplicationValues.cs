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
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Creates the values of the members of the applications.
/// </summary>
internal static class ApplicationValues
{
    private static readonly string[] AnalysisWorkflows = ["Annual Building Energy Simulation", "HVAC Systems Loads and Sizing"];

    /// <summary>
    ///     Finds the value of a member of the application without its user interface.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(int revitVersion, string memberName)
    {
        var dataFolder = $@"C:\ProgramData\Autodesk\RVT {revitVersion}";

        return memberName switch
        {
            "ActiveAddInId" => NullObject,
            "SubVersionNumber" => $"{revitVersion}.{SampleRandom.Create($"Application/{revitVersion}/{memberName}").Int(0, 4)}",
            "VersionBuild" => CreateBuild(revitVersion),
            "DefaultViewDiscipline" => Enumeration("Coordination"),
            "IsInAPIContext" => true,
            "IsJournalPlaying" or "AllowNavigationDuringRedraw" => false,
            "CurrentUsersAddinsDataFolderPath" => File($@"C:\Users\architect\AppData\Roaming\Autodesk\Revit\Addins\{revitVersion}"),
            "DefaultIFCProjectTemplate" => "",
            "ExportIFCCategoryTable" => File($@"{dataFolder}\exportlayers-ifc-IAI.txt"),
            "ImportIFCCategoryTable" => File($@"{dataFolder}\importIFCClassMapping.txt"),
            "PointCloudsRootPath" => File(@"C:\Users\architect\Documents\PointClouds"),
            "SharedComponentsLocation" => File(@"C:\Program Files\Common Files\Autodesk Shared\Components"),
            "SystemsAnalysisWorkfilesRootPath" => File(@"C:\Users\architect\AppData\Local\Temp"),
            "GetLibraryPaths" => Variants("System.String", ("Imperial Library", $@"{dataFolder}\Libraries\English-Imperial"), ("Metric Library", $@"{dataFolder}\Libraries\English")),
            "GetSystemsAnalysisWorkflowNames" => Collection([.. AnalysisWorkflows.Select(static workflow => new SampleObject("System.String", workflow))]),
            "GetSystemsAnalysisWorkflows" => Variants("System.String", [.. AnalysisWorkflows.Select(workflow => (workflow, $@"{dataFolder}\Systems Analysis\Workflows\{workflow}.osw"))]),
            "GetRevitServerNetworkHosts" => EmptyCollection,
            "CurrentRevitServerAccelerator" or "LoginUserId" or "LSShareVersion" => "",
            // The application has no file with shared parameters
            "OpenSharedParameterFile" => NullObject,
            // The product contains all disciplines
            _ when memberName.StartsWith("Is", StringComparison.Ordinal) && memberName.EndsWith("Enabled", StringComparison.Ordinal) => true,
            _ when memberName.StartsWith("ShowGraphical", StringComparison.Ordinal) => false,
            _ => null
        };
    }

    /// <summary>
    ///     Finds the value of a member of the application with its user interface.
    /// </summary>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? FindUserInterfaceValue(string memberName)
    {
        return memberName switch
        {
            "ActiveAddInId" => NullObject,
            "IsViewerModeActive" or "ProductIsRS" => false,
            "MainWindowExtents" => new SampleObject("Autodesk.Revit.DB.Rectangle", "Rectangle") { Description = "1920 x 1040" },
            "DrawingAreaExtents" => new SampleObject("Autodesk.Revit.DB.Rectangle", "Rectangle") { Description = "1460 x 820" },
            "ControlledApplication" => new SampleObject("Autodesk.Revit.ApplicationServices.ControlledApplication", "ControlledApplication"),
            "LoadedApplications" => new SampleObject("Autodesk.Revit.UI.ExternalApplicationArray", "ExternalApplicationArray"),
            _ => null
        };
    }

    /// <summary>
    ///     Creates the number of a build. Autodesk publishes the first build of a version in the spring of the previous year.
    /// </summary>
    private static string CreateBuild(int revitVersion)
    {
        var date = new DateTime(revitVersion - 1, 2, 1).AddDays(SampleRandom.Create($"Application/{revitVersion}/VersionBuild").Int(0, 45));

        return string.Create(CultureInfo.InvariantCulture, $"{date:yyyyMMdd}_1515(x64)");
    }
}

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

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the members of a document.
/// </summary>
internal static class DocumentValues
{
    private const string NoGuid = "00000000-0000-0000-0000-000000000000";

    /// <summary>
    ///     The warnings with the category and the number of the elements that cause them.
    /// </summary>
    private static readonly (string Text, string Category, int ElementCount)[] Warnings =
    [
        ("Highlighted walls overlap. One of them may be ignored when Revit finds room boundaries.", "Walls", 2),
        ("A wall and a room separation line overlap. One of them may be ignored when Revit finds room boundaries.", "Walls", 1),
        ("There are identical instances in the same place. This will result in double counting in schedules.", "Furniture", 2),
        ("Highlighted floors overlap.", "Floors", 2),
        ("Insert conflicts with joined Wall.", "Doors", 1),
        ("Insert conflicts with joined Wall.", "Windows", 1)
    ];

    /// <summary>
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleDocument document, string memberName)
    {
        return memberName switch
        {
            "Phases" => Collection([.. ProjectElement.PhaseNames.Select((_, index) => ProjectElement.CreatePhase(document, index))]) with { Unit = "phases" },
            "GetWarnings" => Collection(CreateWarnings(document)),
            "PanelTypes" => Collection(document.GetElementTypes("Curtain Panels")),
            "MullionTypes" or "PlanTopologies" or "GetPrintSettingIds" => EmptyCollection,
            "ProjectLocations" => Collection([CreateLocation()]),
            "ActiveProjectLocation" => CreateLocation(),
            "SiteLocation" => new SampleObject("Autodesk.Revit.DB.SiteLocation", "Springfield"),
            "GetUnits" => new SampleObject("Autodesk.Revit.DB.Units", "Units"),
            "GetUnitsElementId" => InvalidElementId,
            "GetActiveEditMode" => Enumeration("None"),
            // The document is on the local computer and has no worksets
            "CloudModelGUID" or "WorksharingCentralGUID" or "WorksharingProjectGUID" => NoGuid,
            "GetHubId" or "GetProjectId" or "GetCloudModelUrn" => "",
            "GetCloudModelPath" or "GetWorksharingCentralModelPath" => NullObject,
            "CanEnableWorksharing" => document.Link is null,
            "CanEnableCloudWorksharing" => document.Link is null,
            "HasAllChangesFromCentral" or "IsCentralModel" or "IsLocalModel" or "IsInEditMode" or "IsBackgroundCalculationInProgress" => false,
            "ReactionsAreUpToDate" => true,
            "MassDisplayTemporaryOverride" => Enumeration("ShowMassByViewSettings"),
            _ => null
        };
    }

    private static SampleObject CreateLocation()
    {
        return new SampleObject("Autodesk.Revit.DB.ProjectLocation", "Internal");
    }

    /// <summary>
    ///     Creates from 5 to 15 warnings.
    /// </summary>
    private static IReadOnlyList<SampleObject> CreateWarnings(SampleDocument document)
    {
        var random = SampleRandom.Create($"{document.Name}/Warnings");
        var count = document.Walls.Count == 0 ? 0 : random.Int(5, 15);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var warning = random.ArrayElement(Warnings);
            var elements = document.GetElements(warning.Category);
            var firstIndex = random.Int(0, elements.Count - warning.ElementCount);

            return CreateWarning(warning.Text, [.. elements.Skip(firstIndex).Take(warning.ElementCount)]);
        })];
    }

    private static SampleObject CreateWarning(string text, IReadOnlyList<SampleElement> elements)
    {
        return new SampleObject("Autodesk.Revit.DB.FailureMessage", text)
        {
            Description = elements is [var element] ? element.Text : string.Create(CultureInfo.InvariantCulture, $"{elements.Count} elements"),
            Values = memberName => memberName switch
            {
                "GetDescriptionText" => text,
                "GetFailingElements" => Collection(elements),
                "GetAdditionalElements" => EmptyCollection,
                "GetSeverity" => Enumeration("Warning"),
                "HasResolutions" => false,
                "GetDefaultResolutionCaption" => "",
                "GetFailureDefinitionId" => new SampleObject("Autodesk.Revit.DB.FailureDefinitionId", StableHash.CreateGuid(text)),
                "IsValidObject" => true,
                _ => null
            }
        };
    }
}

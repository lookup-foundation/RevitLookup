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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Elements.Members;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Creates the rules that find the slow parts of a model.
/// </summary>
internal static class SamplePerformanceRules
{
    /// <summary>
    ///     The identifier of the command that runs a rule.
    /// </summary>
    public const string CheckActionId = "check";

    private static readonly RuleContent[] Content =
    [
        new("Overlapping walls", "Two walls overlap, and Revit counts their area and volume twice.", "Walls", 0.015f),
        new("Duplicate instances in the same place", "Identical instances in one place give wrong quantities in schedules.", "Furniture", 0.02f),
        new("Rooms that are not enclosed", "The area of the room is zero because its boundary is open.", "Rooms", 0.04f),
        new("Rooms with the same number", "A schedule can't tell such rooms apart.", "Rooms", Share: 0),
        new("Views that hide too many elements", "Hiding elements one by one slows down the regeneration of the view.", "Views", 0.08f) { IsEnabled = false },
        new("Views with shadows", "Shadows slow down every change of the view.", "Views", 0.05f),
        new("Views that are not on a sheet", "Unused views make the file larger.", "Views", Share: 1) { IsSuitable = static view => SheetLayout.FindSheetIndex(view.Index) is null },
        new("Off-axis elements", "The element is slightly off axis and may cause inaccuracies.", "Walls", Share: 0),
        new("Large imported CAD files", "Imported lines slow down each view that shows them.", "Generic Models", Share: 0) { IsEnabled = false },
        new("Unused materials", "No element uses the material.", "Materials", Share: 1) { IsSuitable = static material => !MaterialSelection.IsUsed(material.Name) }
    ];

    /// <summary>
    ///     Creates the rules.
    /// </summary>
    /// <returns>The rules.</returns>
    public static IReadOnlyList<SampleObject> Create()
    {
        return Content.Select(CreateRule).ToArray();
    }

    /// <summary>
    ///     Creates the messages about the elements that break a rule.
    /// </summary>
    /// <param name="ruleName">The name of the rule.</param>
    /// <param name="getElements">The function that returns the elements of a category.</param>
    /// <returns>The messages.</returns>
    public static IReadOnlyList<SampleObject> Check(string ruleName, Func<string, IReadOnlyList<SampleElement>> getElements)
    {
        var rule = Content.Single(content => content.Name == ruleName);

        return getElements(rule.Category).Where(element => rule.IsSuitable(element) && element.CreateRandom(rule.Name).Bool(rule.Share)).Select((element, index) => new SampleObject("Autodesk.Revit.DB.FailureMessage", rule.Name)
        {
            Key = $"Rules[\"{rule.Name}\"][{index}]",
            Description = element.Text,
            Values = memberName => memberName switch
            {
                "GetDescriptionText" => rule.Description,
                "GetSeverity" => Enumeration("Warning"),
                "GetFailingElements" => Collection([element]),
                "GetAdditionalElements" => EmptyCollection,
                "HasResolutions" => false,
                _ => null
            }
        }).ToArray();
    }

    private static SampleObject CreateRule(RuleContent rule)
    {
        return new SampleObject("Autodesk.Revit.DB.PerformanceAdviserRuleId", rule.Name)
        {
            Key = $"Rules[\"{rule.Name}\"]",
            Description = rule.IsEnabled ? null : "Off",
            Summary = rule.Description,
            Actions = [new ObjectAction { Id = CheckActionId, Name = "Check the Model", CanExecute = true, ChangesModel = false }],
            Values = memberName => memberName switch
            {
                "Guid" => StableHash.CreateGuid(rule.Name),
                _ => default(SampleValue?)
            }
        };
    }

    private sealed record RuleContent(string Name, string Description, string Category, float Share)
    {
        public bool IsEnabled { get; init; } = true;

        public Func<SampleElement, bool> IsSuitable { get; init; } = static _ => true;
    }
}

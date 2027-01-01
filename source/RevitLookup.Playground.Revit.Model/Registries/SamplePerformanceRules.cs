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

using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Elements.Members;
using RevitLookup.Playground.Revit.Model.Views;

namespace RevitLookup.Playground.Revit.Model.Registries;

/// <summary>
///     Contains the rules that check the performance of the model.
/// </summary>
internal static class SamplePerformanceRules
{
    /// <summary>
    ///     Gets the rules in the order of Revit.
    /// </summary>
    public static IReadOnlyList<PerformanceRule> All { get; } =
    [
        new("Overlapping walls", "Two walls overlap, and Revit counts their area and volume twice.", "Walls", 0.015f),
        new("Duplicate instances in the same place", "Identical instances in one place give wrong quantities in schedules.", "Furniture", 0.02f),
        new("Rooms that are not enclosed", "The area of the room is zero because its boundary is open.", "Rooms", 0.04f),
        new("Rooms with the same number", "A schedule can't tell such rooms apart.", "Rooms", Probability: 0),
        new("Views that hide too many elements", "Hiding elements one by one slows down the regeneration of the view.", "Views", 0.08f) { IsEnabled = false },
        new("Views with shadows", "Shadows slow down every change of the view.", "Views", 0.05f),
        new("Views that are not on a sheet", "Unused views make the file larger.", "Views", Probability: 1) { Filter = static view => SheetLayout.FindSheetIndex(view.Index) is null },
        new("Off-axis elements", "The element is slightly off axis and may cause inaccuracies.", "Walls", Probability: 0),
        new("Large imported CAD files", "Imported lines slow down each view that shows them.", "Generic Models", Probability: 0) { IsEnabled = false },
        new("Unused materials", "No element uses the material.", "Materials", Probability: 1) { Filter = static material => !MaterialSelection.IsUsed(material.Name) }
    ];

    /// <summary>
    ///     Returns a rule.
    /// </summary>
    /// <param name="guid">The GUID of the rule.</param>
    /// <returns>The rule.</returns>
    public static PerformanceRule Get(Guid guid)
    {
        return All.First(rule => rule.Guid == guid);
    }
}

/// <summary>
///     Represents a rule that checks the performance of the model.
/// </summary>
/// <param name="Name">The name of the rule.</param>
/// <param name="Description">The result of the problem.</param>
/// <param name="Category">The category of the elements that the rule checks.</param>
/// <param name="Probability">The probability that an element has the problem.</param>
internal sealed record PerformanceRule(string Name, string Description, string Category, float Probability)
{
    /// <summary>
    ///     Gets the GUID of the rule.
    /// </summary>
    public Guid Guid { get; } = Guid.Parse(StableHash.CreateGuid(Name));

    /// <summary>
    ///     Gets a value indicating whether Revit checks the rule together with the other ones.
    /// </summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>
    ///     Gets the function that selects the elements that can have the problem.
    /// </summary>
    public Func<SampleElement, bool> Filter { get; init; } = static _ => true;

    /// <summary>
    ///     Checks a document.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>A message for each element with the problem.</returns>
    public IEnumerable<FailureMessage> Check(SampleDocument document)
    {
        return document.GetElements(Category).Where(element => Filter(element) && element.CreateRandom(Name).Bool(Probability)).Select(element => new FailureMessage(Description, FailureSeverity.Warning, element));
    }
}

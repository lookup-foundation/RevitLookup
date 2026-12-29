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

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Selects the phases in which the elements appear and disappear.
/// </summary>
/// <remarks>A door, a window, and a panel are demolished together with their wall. A new wall contains only new elements.</remarks>
internal static class PhaseValues
{
    private const int ExistingPhase = 0;
    private const int NewPhase = 1;

    /// <summary>
    ///     Finds the phase in which the builders create an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The phase, or <see langword="null" /> if the element has no phases.</returns>
    public static ProjectElement? FindCreatedPhase(SampleElement element)
    {
        return HasPhases(element) ? ProjectElement.GetPhase(element.Document, GetCreatedPhase(element)) : null;
    }

    /// <summary>
    ///     Finds the phase in which the builders demolish an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The phase, or <see langword="null" /> if the element remains.</returns>
    public static ProjectElement? FindDemolishedPhase(SampleElement element)
    {
        return HasPhases(element) && IsDemolished(element) ? ProjectElement.GetPhase(element.Document, NewPhase) : null;
    }

    /// <summary>
    ///     Returns the state of an element at the end of a phase.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="phase">The index of the phase.</param>
    /// <returns>The state.</returns>
    public static ElementOnPhaseStatus GetStatus(SampleElement element, int phase)
    {
        if (!HasPhases(element))
        {
            return ElementOnPhaseStatus.None;
        }

        var createdPhase = GetCreatedPhase(element);
        if (phase < createdPhase)
        {
            return ElementOnPhaseStatus.Future;
        }

        return phase == NewPhase && IsDemolished(element) ? ElementOnPhaseStatus.Demolished : phase == createdPhase ? ElementOnPhaseStatus.New : ElementOnPhaseStatus.Existing;
    }

    private static bool HasPhases(SampleElement element)
    {
        return element.Category.HasLevel && element is not SampleElementType;
    }

    private static int GetCreatedPhase(SampleElement element)
    {
        return element switch
        {
            SampleRoom => NewPhase,
            SampleWall { StackedOwner: { } owner } => GetCreatedPhase(owner),
            SampleFamilyInstance { IsPanel: true } panel => GetCreatedPhase(panel.FindHost()!),
            SampleFamilyInstance instance when instance.FindHost() is { } host && (GetCreatedPhase(host) == NewPhase || IsDemolished(host)) => GetCreatedPhase(host),
            _ => element.CreateRandom("CreatedPhaseId").Bool(0.18f) ? ExistingPhase : NewPhase
        };
    }

    private static bool IsDemolished(SampleElement element)
    {
        return element switch
        {
            SampleWall { StackedOwner: { } owner } => IsDemolished(owner),
            SampleFamilyInstance { IsPanel: true } panel => IsDemolished(panel.FindHost()!),
            SampleFamilyInstance instance when instance.FindHost() is { } host && IsDemolished(host) => true,
            _ => GetCreatedPhase(element) == ExistingPhase && element.CreateRandom("DemolishedPhaseId").Bool(0.35f)
        };
    }
}

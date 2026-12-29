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

using static RevitLookup.Playground.Revit.Model.SampleValues;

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
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if the member doesn't concern the phases.</returns>
    public static SampleValue? Find(SampleElement element, string memberName)
    {
        var hasPhases = element.Category.HasLevel && element is not SampleElementType;

        return memberName switch
        {
            "HasPhases" => hasPhases,
            "ArePhasesModifiable" => hasPhases && element is not SampleRoom && element.Category.Name != "Curtain Panels",
            "CreatedPhaseId" => hasPhases ? ProjectElement.CreatePhase(element.Document, GetCreatedPhase(element)) : InvalidElementId,
            "DemolishedPhaseId" => hasPhases && IsDemolished(element) ? ProjectElement.CreatePhase(element.Document, NewPhase) : InvalidElementId,
            "GetPhaseStatus" => CreateVariants("Autodesk.Revit.DB.ElementOnPhaseStatus", phase => hasPhases ? GetStatus(element, phase) : "None"),
            "IsPhaseCreatedValid" => CreateVariants("System.Boolean", _ => hasPhases ? "true" : "false"),
            "IsCreatedPhaseOrderValid" => CreateVariants("System.Boolean", phase => hasPhases && (!IsDemolished(element) || phase <= NewPhase) ? "true" : "false"),
            "IsPhaseDemolishedValid" or "IsDemolishedPhaseOrderValid" => CreateVariants("System.Boolean", phase => hasPhases && phase >= GetCreatedPhase(element) ? "true" : "false"),
            _ => null
        };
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

    private static string GetStatus(SampleElement element, int phase)
    {
        var createdPhase = GetCreatedPhase(element);
        if (phase < createdPhase)
        {
            return "Future";
        }

        return phase == NewPhase && IsDemolished(element) ? "Demolished" : phase == createdPhase ? "New" : "Existing";
    }

    private static SampleCollection CreateVariants(string type, Func<int, string> getResult)
    {
        return Variants(type, [.. ProjectElement.PhaseNames.Select((name, phase) => (name, getResult(phase)))]);
    }
}

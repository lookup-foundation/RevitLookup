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

using Bogus;
using RevitLookup.Playground.Revit.Model.Constructions;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the members of a compound structure and its layers.
/// </summary>
internal static class CompoundStructureValues
{
    /// <summary>
    ///     The <see href="https://help.autodesk.com/cloudhelp/2026/ENU/Revit-API-MainReference/files/html/8f5e9e2d-e1fa-2229-9717-dd2130651d03.htm">default priority</see> of a membrane.
    /// </summary>
    private const int MembranePriority = 999;

    /// <summary>
    ///     Finds the value of a member of a structure.
    /// </summary>
    /// <param name="construction">The type of the wall or the floor.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(Construction construction, string memberName)
    {
        return memberName switch
        {
            "GetFirstCoreLayerIndex" => construction.FirstCoreLayer,
            "GetLastCoreLayerIndex" => construction.LastCoreLayer,
            "StructuralMaterialIndex" => construction.FirstCoreLayer,
            // The structure has no layer with a variable thickness
            "VariableLayerIndex" => -1,
            "IsEmpty" or "HasStructuralDeck" or "IsVerticallyCompound" => false,
            "IsVerticallyHomogeneous" or "IsValidObject" => true,
            "EndCap" => Enumeration(CreateRandom(construction, memberName).WeightedRandom(["None", "Exterior", "Interior"], [0.6f, 0.25f, 0.15f])),
            "OpeningWrapping" => Enumeration(CreateRandom(construction, memberName).WeightedRandom(["None", "Exterior", "Interior", "ExteriorAndInterior"], [0.4f, 0.25f, 0.15f, 0.2f])),
            "SampleHeight" or "CutoffHeight" or "MinimumSampleHeight" => new SampleFailure("Autodesk.Revit.Exceptions.InvalidOperationException", "This operation is valid only for vertically compound structures."),
            _ => null
        };
    }

    /// <summary>
    ///     Finds the value of a member of a layer.
    /// </summary>
    /// <param name="layer">The layer.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? FindLayerValue(ConstructionLayer layer, string memberName)
    {
        return memberName switch
        {
            // Revit joins the layers of two walls in the order of these numbers
            "LayerPriority" => layer.Function switch
            {
                ConstructionLayer.Structure => 1,
                ConstructionLayer.Substrate => 2,
                ConstructionLayer.Insulation => 3,
                ConstructionLayer.ExteriorFinish => 4,
                ConstructionLayer.InteriorFinish => 5,
                _ => MembranePriority
            },
            // Only a finish wraps the end of a wall
            "LayerCapFlag" => layer.Function is ConstructionLayer.ExteriorFinish or ConstructionLayer.InteriorFinish,
            "DeckEmbeddingType" => Enumeration("Invalid"),
            "DeckProfileId" => InvalidElementId,
            "IsValidObject" => true,
            _ => null
        };
    }

    private static Randomizer CreateRandom(Construction construction, string memberName)
    {
        return SampleRandom.Create($"CompoundStructure/{construction.Name}/{memberName}");
    }
}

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
using RevitLookup.Playground.Revit.Model.Constructions;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Selects the properties of the walls that only their parameters show.
/// </summary>
internal static class WallProperties
{
    private static readonly string[] Zones = ["North wing", "South wing", "East wing", "West wing", "Core", "Atrium"];

    /// <summary>
    ///     Finds the material of the studs.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns>The material, or <see langword="null" /> if the wall has no studs.</returns>
    public static string? GetStudMaterial(SampleWall wall)
    {
        var materials = wall.Construction.Layers.Select(static layer => layer.Material).ToArray();

        return materials.Contains(BuildingMaterials.MetalStud) ? "Metal"
            : materials.Contains(BuildingMaterials.WoodStud) ? "Wood"
            : null;
    }

    /// <summary>
    ///     Selects the fire compartment.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns>The code of the compartment.</returns>
    public static string GetFireCompartment(SampleWall wall)
    {
        return string.Create(CultureInfo.InvariantCulture, $"FC-{wall.CreateRandom("Fire Compartment").Int(1, 12):00}");
    }

    /// <summary>
    ///     Selects the part of the building with the fire compartment.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns>The name of the part.</returns>
    public static string GetZone(SampleWall wall)
    {
        return wall.CreateRandom("Fire Compartment/Zone").ArrayElement(Zones);
    }

    /// <summary>
    ///     Selects the line at which a person drew the wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns>The position in the list of Revit. The first one is the center of the wall.</returns>
    public static int GetLocationLine(SampleWall wall)
    {
        return wall.CreateRandom("Location Line").WeightedRandom([0, 1, 2, 3, 4, 5], [0.45f, 0.15f, 0.2f, 0.1f, 0.05f, 0.05f]);
    }

    /// <summary>
    ///     Determines whether the wall limits the rooms.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns><see langword="true" /> for most walls.</returns>
    public static bool IsRoomBounding(SampleWall wall)
    {
        return wall.CreateRandom("Room Bounding").Bool(0.93f);
    }

    /// <summary>
    ///     Determines whether a floor or a roof cuts an end of the wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <param name="end">The base or the top.</param>
    /// <returns><see langword="true" /> for a small part of the walls.</returns>
    public static bool IsAttached(SampleWall wall, string end)
    {
        return wall.CreateRandom($"{end} is Attached").Bool(end == "Top" ? 0.12f : 0.04f);
    }
}

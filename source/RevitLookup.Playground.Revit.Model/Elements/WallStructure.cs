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

using RevitLookup.Playground.Revit.Model.Constructions;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Creates the drawings and the objects of the layers in the wall types and in the floor types.
/// </summary>
internal static class WallStructure
{
    /// <summary>
    ///     Finds the layers of a type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The layers from the exterior side of a wall or from the top of a floor, or an empty list if the type has none.</returns>
    public static IReadOnlyList<ConstructionLayer> GetLayers(string typeName)
    {
        return FindConstruction(typeName)?.Layers ?? [];
    }

    /// <summary>
    ///     Returns the thickness of a type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The thickness in millimeters.</returns>
    public static double GetWidth(string typeName)
    {
        return FindConstruction(typeName)?.WidthMillimeters ?? 0;
    }

    /// <summary>
    ///     Finds the layers of a type with the limits of the core.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The construction, or <see langword="null" /> if the type is not a wall or a floor.</returns>
    public static Construction? FindConstruction(string typeName)
    {
        return WallConstructions.Find(typeName) ?? FloorConstructions.Find(typeName);
    }
}

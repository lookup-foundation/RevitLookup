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

namespace RevitLookup.Playground.Revit.Model.Constructions;

/// <summary>
///     Represents the structure of a wall type or a floor type.
/// </summary>
/// <param name="Name">The name of the type.</param>
/// <param name="Layers">The layers from the exterior side of a wall or from the top of a floor, or an empty list if the type has none.</param>
internal sealed record Construction(string Name, IReadOnlyList<ConstructionLayer> Layers)
{
    private static readonly string[] LoadBearingMaterials = [BuildingMaterials.CastConcrete, BuildingMaterials.MasonryUnits, BuildingMaterials.CrossLaminatedTimber, "Autoclaved Aerated Concrete"];

    /// <summary>
    ///     Gets or initializes the structure of a wall type.
    /// </summary>
    public ConstructionKind Kind { get; init; }

    /// <summary>
    ///     Gets or initializes the hours for which the type resists a fire, or <see langword="null" /> if it has no rating.
    /// </summary>
    public int? FireRatingHours { get; init; }

    /// <summary>
    ///     Gets or initializes the thickness in millimeters. A stacked wall has the thickness of its lower member.
    /// </summary>
    public double WidthMillimeters { get; init; } = Math.Round(Layers.Sum(static layer => layer.WidthMillimeters), 3);

    /// <summary>
    ///     Gets the position of the first layer of the core, or -1 if the type has no layers.
    /// </summary>
    public int FirstCoreLayer { get; } = Layers.Index().Where(static layer => layer.Item.Function == ConstructionLayer.Structure).Select(static layer => layer.Index).FirstOrDefault(-1);

    /// <summary>
    ///     Gets the position of the last layer of the core, or -1 if the type has no layers.
    /// </summary>
    public int LastCoreLayer { get; } = Layers.Index().Where(static layer => layer.Item.Function == ConstructionLayer.Structure).Select(static layer => layer.Index).LastOrDefault(-1);

    /// <summary>
    ///     Gets a value indicating whether the core can support a floor.
    /// </summary>
    public bool IsLoadBearing => Layers.Any(static layer => layer.Function == ConstructionLayer.Structure && LoadBearingMaterials.Contains(layer.Material));
}

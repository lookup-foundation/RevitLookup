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

using System.Collections.Frozen;
using static RevitLookup.Playground.Revit.Model.Constructions.BuildingMaterials;
using static RevitLookup.Playground.Revit.Model.Constructions.ConstructionLayer;

namespace RevitLookup.Playground.Revit.Model.Constructions;

/// <summary>
///     Creates the floor types.
/// </summary>
internal static class FloorConstructions
{
    private const int TypeCount = 10;

    /// <summary>
    ///     The distance between the types of two neighboring floors. It has no common divisor with the number of the types.
    /// </summary>
    private const int TypeStep = 7;

    private static readonly (string Material, string Name, double Width)[] Finishes =
    [
        ("Carpet Tile, Slate", "Carpet", 6.5),
        ("Vinyl Composition Tile", "Vinyl", 3.2),
        ("Porcelain Tile, Travertine", "Porcelain", 10),
        ("Terrazzo", "Terrazzo", 13),
        ("Oak, White", "Oak", 19)
    ];

    /// <summary>
    ///     Gets the floor types.
    /// </summary>
    public static IReadOnlyList<Construction> All { get; } = Create();

    private static readonly FrozenDictionary<string, Construction> ConstructionsByName = All.ToFrozenDictionary(static construction => construction.Name);

    /// <summary>
    ///     Finds a floor type by its name.
    /// </summary>
    /// <param name="name">The name of the type.</param>
    /// <returns>The type, or <see langword="null" /> if no floor type has the name.</returns>
    public static Construction? Find(string name)
    {
        return ConstructionsByName.GetValueOrDefault(name);
    }

    /// <summary>
    ///     Selects the type of a floor.
    /// </summary>
    /// <param name="floorIndex">The index of the floor.</param>
    /// <returns>The index of the type.</returns>
    public static int GetTypeIndex(int floorIndex)
    {
        return floorIndex * TypeStep % All.Count;
    }

    private static IReadOnlyList<Construction> Create()
    {
        var random = SampleRandom.Create("Floor types");
        var constructions = new Dictionary<string, Construction>
        {
            ["Concrete 200 mm"] = new("Concrete 200 mm", [new ConstructionLayer(Structure, CastConcrete, 200)]),
            ["Raised Access Floor"] = new("Raised Access Floor", [new ConstructionLayer(InteriorFinish, "Raised Floor Panel", 35), new ConstructionLayer(Insulation, Air, 115), new ConstructionLayer(Structure, CastConcrete, 150)])
        };

        while (constructions.Count < TypeCount)
        {
            var finish = random.ArrayElement(Finishes);
            var (material, structureName, width) = random.ArrayElement([(CastConcrete, "Concrete", random.ArrayElement([150d, 200, 250])), (CrossLaminatedTimber, "CLT", random.ArrayElement([175d, 245])), ("Wood Stud Layer", "Wood Joist", random.ArrayElement([235d, 286]))]);
            var screed = random.ArrayElement([40d, 50, 65]);
            var insulation = random.ArrayElement([25d, 38, 51]);
            var name = $"{finish.Name} on {structureName} {width:0} mm";

            constructions.TryAdd(name, new Construction(name,
            [
                new ConstructionLayer(ExteriorFinish, finish.Material, finish.Width),
                new ConstructionLayer(Substrate, "Cement Screed", screed),
                new ConstructionLayer(Insulation, RigidInsulation, insulation),
                new ConstructionLayer(Structure, material, width)
            ]));
        }

        return [.. constructions.Values];
    }
}

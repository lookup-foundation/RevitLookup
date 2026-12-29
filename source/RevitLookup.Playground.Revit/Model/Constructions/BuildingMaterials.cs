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

namespace RevitLookup.Playground.Revit.Model.Constructions;

/// <summary>
///     Defines the materials of the building.
/// </summary>
internal static class BuildingMaterials
{
    public const string Air = "Air";
    public const string AirBarrier = "Air Barrier Membrane";
    public const string CastConcrete = "Concrete, Cast-in-Place";
    public const string CrossLaminatedTimber = "Cross-Laminated Timber";
    public const string GypsumBoard = "Gypsum Wall Board";
    public const string GypsumBoardTypeX = "Gypsum Wall Board, Type X";
    public const string GypsumSheathing = "Gypsum Sheathing";
    public const string MasonryUnits = "Concrete Masonry Units";
    public const string MetalStud = "Metal Stud Layer";
    public const string MineralWool = "Mineral Wool";
    public const string RigidInsulation = "Rigid Insulation";
    public const string VaporRetarder = "Vapor Retarder";
    public const string Waterproofing = "Waterproofing Membrane";
    public const string WoodStud = "Wood Stud Layer";

    /// <summary>
    ///     The number of the materials that an empty project contains.
    /// </summary>
    public const int EmptyProjectCount = 8;

    /// <summary>
    ///     The <see href="https://gist.github.com/lunohodov/1995178">RAL Classic colors</see> of the finishes.
    /// </summary>
    private static readonly (string Name, string Color)[] RalColors =
    [
        ("RAL 9010 Pure White", "#F1EDE1"),
        ("RAL 9016 Traffic White", "#F1F1EA"),
        ("RAL 9001 Cream", "#E9E0D2"),
        ("RAL 9002 Grey White", "#D6D5CB"),
        ("RAL 9005 Jet Black", "#0E0E10"),
        ("RAL 9006 White Aluminium", "#A1A1A0"),
        ("RAL 9007 Grey Aluminium", "#868581"),
        ("RAL 9018 Papyrus White", "#C8CBC4"),
        ("RAL 1013 Oyster White", "#E3D9C7"),
        ("RAL 1015 Light Ivory", "#E6D2B5"),
        ("RAL 1019 Grey Beige", "#A48F7A"),
        ("RAL 3009 Oxide Red", "#6D342D"),
        ("RAL 3012 Beige Red", "#C5856D"),
        ("RAL 5003 Sapphire Blue", "#1F3855"),
        ("RAL 5014 Pigeon Blue", "#637D96"),
        ("RAL 5024 Pastel Blue", "#6093AC"),
        ("RAL 6005 Moss Green", "#114232"),
        ("RAL 6011 Reseda Green", "#6B7C59"),
        ("RAL 6019 Pastel Green", "#B9CEAC"),
        ("RAL 6021 Pale Green", "#8A9977"),
        ("RAL 7015 Slate Grey", "#4F5358"),
        ("RAL 7016 Anthracite Grey", "#383E42"),
        ("RAL 7032 Pebble Grey", "#B5B0A1"),
        ("RAL 7035 Light Grey", "#C5C7C4"),
        ("RAL 7037 Dusty Grey", "#7A7B7A"),
        ("RAL 7044 Silk Grey", "#B7B3A8"),
        ("RAL 8014 Sepia Brown", "#4A3526"),
        ("RAL 8017 Chocolate Brown", "#442F29")
    ];

    /// <summary>
    ///     Gets the materials. An empty project contains the first of them.
    /// </summary>
    public static IReadOnlyList<BuildingMaterial> All { get; } =
    [
        new("Brick, Common", "Brick", "#AA5C46"),
        new(MasonryUnits, "Masonry", "#979792"),
        new(GypsumBoard, "Gypsum", "#E4E2DC"),
        new(MetalStud, "Metal", "#7E8A94"),
        new(RigidInsulation, "Insulation", "#ECC878"),
        new("Glass, Clear Glazing", "Glass", "#96C3D2") { Transparency = 75 },
        new(CastConcrete, "Concrete", "#B2B0AA"),
        new("Oak, White", "Wood", "#C4A070"),
        new("Brick, Red Facing", "Brick", "#9C4A3A"),
        new("Brick, Buff Facing", "Brick", "#C9A679"),
        new("Brick, Charcoal Facing", "Brick", "#4B4644"),
        new("Brick, White Glazed", "Brick", "#E9E6DD"),
        new("Stone, Limestone", "Stone", "#D3C7AE"),
        new("Stone, Granite", "Stone", "#8B8582"),
        new("Stone, Sandstone", "Stone", "#C8A77A"),
        new("Stone, Slate", "Stone", "#5A6068"),
        new("Stone, Marble", "Stone", "#E6E3DE"),
        new("Concrete Masonry Units, Split Face", "Masonry", "#A8A196"),
        new("Autoclaved Aerated Concrete", "Masonry", "#DAD8D0"),
        new("Terracotta Panel, Natural", "Ceramic", "#B5633F"),
        new("Terracotta Panel, Sand", "Ceramic", "#D1AF86"),
        new(GypsumBoardTypeX, "Gypsum", "#DAD6CB"),
        new("Gypsum Wall Board, Moisture Resistant", "Gypsum", "#BFD3C1"),
        new("Gypsum Wall Board, Abuse Resistant", "Gypsum", "#CFC8BC"),
        new("Gypsum Shaft Liner", "Gypsum", "#CDBFA3"),
        new(GypsumSheathing, "Gypsum", "#D9C66B"),
        new("Cement Board", "Concrete", "#B9B7B1"),
        new("Plaster", "Plaster", "#ECE7DB"),
        new("Stucco, White", "Plaster", "#EFECE3"),
        new("Stucco, Sand", "Plaster", "#D9C7A0"),
        new("Stucco, Ochre", "Plaster", "#C79A4B"),
        new("Stucco, Terracotta", "Plaster", "#BF7452"),
        new("Steel, ASTM A992", "Metal", "#6F7B85"),
        new("Steel, ASTM A500", "Metal", "#75808A"),
        new("Steel, Galvanized", "Metal", "#B4BBC0"),
        new("Stainless Steel, Brushed", "Metal", "#C2C5C6"),
        new("Weathering Steel", "Metal", "#8A4B2D"),
        new("Zinc Panel", "Metal", "#8C9499"),
        new("Copper, Patina", "Metal", "#5E9C86"),
        new("Aluminum, Anodized", "Metal", "#BFC3C6"),
        new("Aluminum Composite Panel, Silver", "Metal", "#C9CCCE"),
        new("Aluminum Composite Panel, Champagne", "Metal", "#CDBE9F"),
        new("Metal Deck", "Metal", "#8E979D"),
        new(WoodStud, "Wood", "#D2B48C"),
        new(CrossLaminatedTimber, "Wood", "#DDBD8B"),
        new("Plywood, Sheathing", "Wood", "#C9A66B"),
        new("Oriented Strand Board", "Wood", "#CFAE74"),
        new("Cedar Siding", "Wood", "#A9683C"),
        new("Larch Siding", "Wood", "#C08A55"),
        new("Walnut", "Wood", "#5F4231"),
        new("Maple", "Wood", "#DDBE93"),
        new("Birch", "Wood", "#E3CFA8"),
        new("Ash", "Wood", "#D8C3A0"),
        new("Bamboo", "Wood", "#D9B970"),
        new("Fiber Cement Board, Grey", "Concrete", "#A6A8A6"),
        new("Fiber Cement Board, Anthracite", "Concrete", "#4A4E51"),
        new("Fiber Cement Board, White", "Concrete", "#E7E7E2"),
        new("High-Pressure Laminate, Teak", "Plastic", "#8C5A34"),
        new("High-Pressure Laminate, Graphite", "Plastic", "#54585A"),
        new(MineralWool, "Insulation", "#C9B458"),
        new("Fiberglass Batt", "Insulation", "#F0B7C0"),
        new("Polyisocyanurate", "Insulation", "#E8D9A8"),
        new("Expanded Polystyrene", "Insulation", "#F2F2EE"),
        new(Air, "Gas", "#DCEBF2") { Transparency = 90 },
        new(AirBarrier, "Membrane", "#4F7FA8"),
        new(VaporRetarder, "Membrane", "#6BAF8D"),
        new(Waterproofing, "Membrane", "#33373A"),
        new("Concrete, Precast", "Concrete", "#C4C2BC"),
        new("Concrete, Lightweight", "Concrete", "#A9A7A0"),
        new("Concrete, Polished", "Concrete", "#9C9B97"),
        new("Cement Screed", "Concrete", "#BDB9AF"),
        new("Glass, Low-E", "Glass", "#8FB8B0") { Transparency = 70 },
        new("Glass, Frosted", "Glass", "#D5E4E6") { Transparency = 45 },
        new("Glass, Fritted", "Glass", "#C7DADC") { Transparency = 55 },
        new("Glass, Bronze Tinted", "Glass", "#8C7355") { Transparency = 50 },
        new("Glass, Spandrel", "Glass", "#3F5563"),
        new("Carpet Tile, Slate", "Textile", "#5B6370"),
        new("Carpet Tile, Moss", "Textile", "#6E7A58"),
        new("Carpet Tile, Sand", "Textile", "#BBA98B"),
        new("Carpet Tile, Navy", "Textile", "#2F3E56"),
        new("Vinyl Composition Tile", "Plastic", "#CFCBC0"),
        new("Rubber Flooring", "Plastic", "#3C3F41"),
        new("Linoleum, Olive", "Plastic", "#8A8A5C"),
        new("Terrazzo", "Stone", "#CBC5B9"),
        new("Ceramic Tile, White", "Ceramic", "#F2F1EC"),
        new("Ceramic Tile, Sage", "Ceramic", "#A9B79C"),
        new("Ceramic Tile, Cobalt", "Ceramic", "#33539E"),
        new("Porcelain Tile, Basalt", "Ceramic", "#55585B"),
        new("Porcelain Tile, Travertine", "Ceramic", "#CDBBA0"),
        new("Fabric, Charcoal", "Textile", "#45474B"),
        new("Fabric, Burgundy", "Textile", "#7A2F3B"),
        new("Fabric, Teal", "Textile", "#2F7F7D"),
        new("Leather, Cognac", "Textile", "#9A5B34"),
        new("Acoustic Ceiling Tile", "Miscellaneous", "#EDEBE4"),
        new("Asphalt", "Earth", "#3F4042"),
        new("Gravel", "Earth", "#A39C8E"),
        new("Topsoil", "Earth", "#6A4E36"),
        new("Grass", "Earth", "#7DA453"),
        new("Water", "Liquid", "#5C98B8") { Transparency = 60 },
        new("Bituminous Roofing", "Miscellaneous", "#2E2F31"),
        new("Joint Sealant, Grey", "Plastic", "#9FA2A3"),
        new("Epoxy Coating", "Paint", "#8FA3A8"),
        new("Raised Floor Panel", "Miscellaneous", "#8F959A"),
        .. RalColors.Take(20).Select(static color => new BuildingMaterial($"Paint, {color.Name}", "Paint", color.Color)),
        .. RalColors.Skip(20).Select(static color => new BuildingMaterial($"Powder Coat, {color.Name}", "Metal", color.Color))
    ];

    private static readonly FrozenDictionary<string, BuildingMaterial> MaterialsByName = All.ToFrozenDictionary(static material => material.Name);

    /// <summary>
    ///     Finds a material by its name.
    /// </summary>
    /// <param name="name">The name of the material.</param>
    /// <returns>The material.</returns>
    public static BuildingMaterial Get(string name)
    {
        return MaterialsByName[name];
    }
}

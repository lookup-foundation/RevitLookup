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
using System.Globalization;
using Bogus;
using static RevitLookup.Playground.Revit.Model.Constructions.BuildingMaterials;
using static RevitLookup.Playground.Revit.Model.Constructions.ConstructionLayer;

namespace RevitLookup.Playground.Revit.Model.Constructions;

/// <summary>
///     Creates the wall types.
/// </summary>
/// <remarks>
///     The generator combines the materials and the thicknesses that the manufacturers and the standards define:
///     the studs of the <see href="https://ssma.com/wp-content/uploads/2024/03/24-3-SSMA-Technical-Guide.pdf">Steel Stud Manufacturers Association</see>,
///     the <see href="https://ccmpa.ca/wp-content/uploads/2012/02/MetricTechnical-Section3-2012.pdf">metric masonry units</see> of CSA A165,
///     the <see href="https://www.usg.com/content/dam/USG_Marketing_Communications/united_states/product_promotional_materials/finished_assets/usg-fire-resistant-assemblies-catalog-en-SA100.pdf">fire-resistant assemblies</see> of USG,
///     the air space of a <see href="https://www.gobrick.com/media/file/28b-brick-veneer-steel-stud-walls.pdf">brick veneer</see>,
///     and the <see href="https://commercial.owenscorning.com/assets/0/321/333/7c0fa13d-e9f1-48ad-93b3-0a24b36578de.pdf">insulation boards</see> of Owens Corning.
/// </remarks>
internal static class WallConstructions
{
    /// <summary>
    ///     The distance between the types of two neighboring walls.
    /// </summary>
    /// <remarks>
    ///     The number has no common divisor with the number of the types, and the walls divide evenly between the types.
    ///     The members of the stacked walls replace the walls of two types. A project contains such unused types.
    /// </remarks>
    private const int TypeStep = 37;

    private const double Gypsum = 12.7;
    private const double GypsumTypeX = 15.9;

    private static readonly double[] MetalStuds = [63.5, 92.1, 101.6, 152.4];
    private static readonly double[] WoodStuds = [89, 140];
    private static readonly double[] MasonryWidths = [90, 140, 190, 240, 290];
    private static readonly double[] InsulationBoards = [25, 38, 51, 76, 102];

    private static readonly (string Material, string Name)[] Veneers =
    [
        ("Brick, Common", "Brick"),
        ("Brick, Red Facing", "Red Brick"),
        ("Brick, Buff Facing", "Buff Brick"),
        ("Brick, Charcoal Facing", "Charcoal Brick"),
        ("Brick, White Glazed", "Glazed Brick"),
        ("Stone, Limestone", "Limestone"),
        ("Stone, Sandstone", "Sandstone"),
        ("Concrete Masonry Units, Split Face", "Split-Face Block")
    ];

    private static readonly (string Material, string Name, double[] Widths)[] Panels =
    [
        ("Fiber Cement Board, Grey", "Fiber Cement", [8, 10, 12]),
        ("Fiber Cement Board, Anthracite", "Anthracite Fiber Cement", [8, 10, 12]),
        ("Aluminum Composite Panel, Silver", "Metal Panel", [4]),
        ("Zinc Panel", "Zinc Panel", [1]),
        ("Terracotta Panel, Natural", "Terracotta", [30, 40]),
        ("High-Pressure Laminate, Teak", "Laminate Panel", [8, 10]),
        ("Cedar Siding", "Cedar Siding", [19]),
        ("Larch Siding", "Larch Siding", [21])
    ];

    private static readonly (string Material, string Name)[] Stuccos = [("Stucco, White", "White Stucco"), ("Stucco, Sand", "Sand Stucco"), ("Stucco, Ochre", "Ochre Stucco"), ("Stucco, Terracotta", "Terracotta Stucco")];

    private static readonly (string Material, string Name, double Width)[] PartitionFinishes =
    [
        ("Ceramic Tile, White", "White Tile", 8),
        ("Ceramic Tile, Sage", "Sage Tile", 8),
        ("Porcelain Tile, Basalt", "Basalt Tile", 10),
        ("Oak, White", "Oak Paneling", 19),
        ("Walnut", "Walnut Paneling", 19)
    ];

    private static readonly string[] CurtainWallNames = ["Curtain Wall Storefront", "Curtain Wall Unitized", "Curtain Wall Stick", "Curtain Wall Spandrel", "Curtain Wall Point Fixed", "Curtain Wall Double Skin"];

    private static readonly IReadOnlyList<Construction> CavityWalls = Create("Cavity", count: 18, CreateCavityWall);
    private static readonly IReadOnlyList<Construction> RainScreens = Create("Rain Screen", count: 14, CreateRainScreen);

    /// <summary>
    ///     The lower member of the stacked wall: masonry with a veneer.
    /// </summary>
    private static readonly Construction LowerMember = CavityWalls.First(static construction => construction.Layers.Any(static layer => layer.Material == MasonryUnits));

    /// <summary>
    ///     The upper member of the stacked wall: panels on studs.
    /// </summary>
    private static readonly Construction UpperMember = RainScreens.First(static construction => construction.Layers.Any(static layer => layer.Material == MetalStud));

    /// <summary>
    ///     Gets the wall types.
    /// </summary>
    public static IReadOnlyList<Construction> All { get; } =
    [
        .. Create("Partition", count: 24, CreatePartition),
        .. Create("Blockwork", count: 8, CreateBlockwork),
        .. Create("Core", count: 8, CreateCore),
        .. CavityWalls,
        .. RainScreens,
        .. Create("Stucco", count: 6, CreateStuccoWall),
        .. Create("Solid", count: 4, CreateSolidFacade),
        .. Create("Foundation", count: 4, CreateFoundation),
        .. Create("Retaining", count: 3, CreateRetainingWall),
        .. CurtainWallNames.Select(static name => new Construction(name, []) { Kind = ConstructionKind.Curtain }),
        new("Exterior - Brick Over Block", []) { Kind = ConstructionKind.Stacked, WidthMillimeters = LowerMember.WidthMillimeters }
    ];

    private static readonly FrozenDictionary<string, Construction> ConstructionsByName = All.ToFrozenDictionary(static construction => construction.Name);

    private static readonly int StackedIndex = All.Count - 1;
    private static readonly int LowerMemberIndex = GetIndex(LowerMember);
    private static readonly int UpperMemberIndex = GetIndex(UpperMember);

    /// <summary>
    ///     Finds a wall type by its name.
    /// </summary>
    /// <param name="name">The name of the type.</param>
    /// <returns>The type, or <see langword="null" /> if no wall type has the name.</returns>
    public static Construction? Find(string name)
    {
        return ConstructionsByName.GetValueOrDefault(name);
    }

    /// <summary>
    ///     Selects the type of a wall.
    /// </summary>
    /// <param name="wallIndex">The index of the wall.</param>
    /// <returns>The index of the type.</returns>
    public static int GetTypeIndex(int wallIndex)
    {
        return FindStackedOwner(wallIndex) switch
        {
            { } ownerIndex when wallIndex == ownerIndex + 1 => LowerMemberIndex,
            not null => UpperMemberIndex,
            null => GetOriginalTypeIndex(wallIndex)
        };
    }

    /// <summary>
    ///     Finds the stacked wall that contains a wall. The two walls after a stacked wall are its members.
    /// </summary>
    /// <param name="wallIndex">The index of the wall.</param>
    /// <returns>The index of the stacked wall, or <see langword="null" /> if the wall is independent.</returns>
    public static int? FindStackedOwner(int wallIndex)
    {
        return wallIndex >= 1 && GetOriginalTypeIndex(wallIndex - 1) == StackedIndex ? wallIndex - 1
            : wallIndex >= 2 && GetOriginalTypeIndex(wallIndex - 2) == StackedIndex ? wallIndex - 2
            : null;
    }

    private static int GetIndex(Construction construction)
    {
        return All.Index().First(item => item.Item == construction).Index;
    }

    private static int GetOriginalTypeIndex(int wallIndex)
    {
        return (int)((long)wallIndex * TypeStep % All.Count);
    }

    /// <summary>
    ///     Creates types until the required number of them differ in the name and in the layers.
    /// </summary>
    private static IReadOnlyList<Construction> Create(string kind, int count, Func<Randomizer, Construction> create)
    {
        var random = SampleRandom.Create($"Wall types/{kind}");
        var names = new HashSet<string>();
        var structures = new HashSet<string>();
        var constructions = new List<Construction>();

        while (constructions.Count < count)
        {
            var construction = create(random);
            if (!names.Contains(construction.Name) && structures.Add(string.Join('|', construction.Layers)))
            {
                names.Add(construction.Name);
                constructions.Add(construction);
            }
        }

        return constructions;
    }

    /// <summary>
    ///     Creates a stud partition. One layer of Type X boards on each side resists a fire for one hour, and two layers resist it for two hours.
    /// </summary>
    private static Construction CreatePartition(Randomizer random)
    {
        var (board, width, boardCount, rating) = random.WeightedRandom<(string, double, int, int?)>(
            [(GypsumBoard, Gypsum, 1, null), ("Gypsum Wall Board, Moisture Resistant", Gypsum, 1, null), ("Gypsum Wall Board, Abuse Resistant", GypsumTypeX, 1, null), (GypsumBoardTypeX, GypsumTypeX, 1, 1), (GypsumBoardTypeX, GypsumTypeX, 2, 2)],
            [0.2f, 0.1f, 0.1f, 0.35f, 0.25f]);

        var boards = Enumerable.Repeat(new ConstructionLayer(InteriorFinish, board, width), boardCount).ToArray();
        var stud = random.Bool(0.8f) ? new ConstructionLayer(Structure, MetalStud, random.ArrayElement(MetalStuds)) : new ConstructionLayer(Structure, WoodStud, random.ArrayElement(WoodStuds));
        ConstructionLayer[] core = random.Bool(0.2f) ? [stud, new ConstructionLayer(Insulation, MineralWool, 25), stud] : [stud];
        var finish = random.ArrayElement(PartitionFinishes);
        var hasFinish = random.Bool(0.35f);

        ConstructionLayer[] layers = [.. hasFinish ? [new ConstructionLayer(ExteriorFinish, finish.Material, finish.Width)] : Array.Empty<ConstructionLayer>(), .. boards, .. core, .. boards];
        var use = core.Length > 1 ? "Acoustic Partition" : "Partition";
        var name = $"Interior - {FormatWidth(layers)}mm {use}{(hasFinish ? $" with {finish.Name}" : string.Empty)}{(rating is null ? string.Empty : $" ({rating}-hr)")}";

        return new Construction(name, layers) { FireRatingHours = rating };
    }

    private static Construction CreateBlockwork(Randomizer random)
    {
        var block = random.ArrayElement(MasonryWidths);
        var (finish, width, name) = random.ArrayElement<(string?, double, string)>([(null, 0, string.Empty), ("Plaster", 13, " Plastered"), (GypsumBoard, Gypsum, " Lined")]);
        ConstructionLayer[] sides = finish is null ? [] : [new ConstructionLayer(InteriorFinish, finish, width)];

        return new Construction($"Interior - Blockwork {block:0}{name}", [.. sides, new ConstructionLayer(Structure, MasonryUnits, block), .. sides]);
    }

    private static Construction CreateCore(Randomizer random)
    {
        var concrete = random.ArrayElement([200d, 250, 300]);
        var timber = random.ArrayElement([105d, 175, 245]);
        var stud = random.ArrayElement(MetalStuds[..3]);
        var board = new ConstructionLayer(InteriorFinish, GypsumBoardTypeX, GypsumTypeX);

        return random.Int(0, 3) switch
        {
            0 => new Construction($"Interior - Concrete {concrete:0}mm", [new ConstructionLayer(Structure, CastConcrete, concrete)]),
            1 => new Construction($"Interior - CLT {timber:0}mm", [new ConstructionLayer(Structure, CrossLaminatedTimber, timber), board]),
            2 => CreateNamed("Interior - Shaft Wall {0}mm (2-hr)", [new ConstructionLayer(ExteriorFinish, "Gypsum Shaft Liner", 25.4), new ConstructionLayer(Structure, MetalStud, stud), board, board]) with { FireRatingHours = 2 },
            _ => CreateNamed("Interior - Glazed Partition {0}mm", [new ConstructionLayer(Structure, random.ArrayElement(["Glass, Clear Glazing", "Glass, Frosted"]), random.ArrayElement([10d, 12, 15]))])
        };
    }

    private static Construction CreateCavityWall(Randomizer random)
    {
        var veneer = random.ArrayElement(Veneers);
        var (backup, name) = CreateBackup(random);

        return CreateNamed($"Exterior - {veneer.Name} on {name} {{0}}mm",
        [
            new ConstructionLayer(ExteriorFinish, veneer.Material, random.ArrayElement([90d, 92])),
            new ConstructionLayer(Insulation, Air, random.ArrayElement([25d, 51])),
            new ConstructionLayer(Insulation, random.ArrayElement([RigidInsulation, MineralWool]), random.ArrayElement(InsulationBoards)),
            .. backup
        ]);
    }

    private static Construction CreateRainScreen(Randomizer random)
    {
        var panel = random.ArrayElement(Panels);
        var (backup, name) = CreateBackup(random);

        return CreateNamed($"Exterior - {panel.Name} on {name} {{0}}mm",
        [
            new ConstructionLayer(ExteriorFinish, panel.Material, random.ArrayElement(panel.Widths)),
            new ConstructionLayer(Insulation, Air, random.ArrayElement([19d, 25, 38])),
            new ConstructionLayer(Insulation, MineralWool, random.ArrayElement(InsulationBoards)),
            .. backup
        ]);
    }

    /// <summary>
    ///     Creates a wall with three coats of stucco, which have a total thickness of 7/8 inch.
    /// </summary>
    private static Construction CreateStuccoWall(Randomizer random)
    {
        var stucco = random.ArrayElement(Stuccos);
        var (backup, name) = CreateBackup(random);

        return CreateNamed($"Exterior - {stucco.Name} on {name} {{0}}mm",
        [
            new ConstructionLayer(ExteriorFinish, stucco.Material, 22),
            new ConstructionLayer(Insulation, "Expanded Polystyrene", random.ArrayElement(InsulationBoards)),
            .. backup
        ]);
    }

    private static Construction CreateSolidFacade(Randomizer random)
    {
        var insulation = new ConstructionLayer(Insulation, "Polyisocyanurate", random.ArrayElement(InsulationBoards));
        var board = new ConstructionLayer(InteriorFinish, GypsumBoard, Gypsum);

        return random.Bool()
            ? CreateNamed("Exterior - Precast Sandwich {0}mm", [new ConstructionLayer(ExteriorFinish, "Concrete, Precast", 70), insulation, new ConstructionLayer(Structure, CastConcrete, random.ArrayElement([150d, 200]))])
            : CreateNamed("Exterior - Aerated Concrete {0}mm", [new ConstructionLayer(ExteriorFinish, "Stucco, White", 22), new ConstructionLayer(Structure, "Autoclaved Aerated Concrete", random.ArrayElement([200d, 250, 300])), board]);
    }

    private static Construction CreateFoundation(Randomizer random)
    {
        var concrete = new ConstructionLayer(Structure, CastConcrete, random.ArrayElement([200d, 250, 300, 400]));

        return random.Bool()
            ? new Construction($"Foundation - {concrete.WidthMillimeters:0}mm Concrete", [new ConstructionLayer(Membrane, Waterproofing, 0), concrete])
            : new Construction($"Foundation - {concrete.WidthMillimeters:0}mm Concrete Insulated", [new ConstructionLayer(Insulation, RigidInsulation, random.ArrayElement(InsulationBoards)), new ConstructionLayer(Membrane, Waterproofing, 0), concrete]);
    }

    private static Construction CreateRetainingWall(Randomizer random)
    {
        var concrete = random.ArrayElement([250d, 300, 400, 500]);

        return new Construction($"Retaining - {concrete:0}mm Concrete", [new ConstructionLayer(Structure, CastConcrete, concrete)]);
    }

    /// <summary>
    ///     Creates the part of an exterior wall behind its insulation.
    /// </summary>
    private static (IReadOnlyList<ConstructionLayer> Layers, string Name) CreateBackup(Randomizer random)
    {
        var barrier = new ConstructionLayer(Membrane, AirBarrier, 0);
        var retarder = new ConstructionLayer(Membrane, VaporRetarder, 0);
        var sheathing = new ConstructionLayer(Substrate, random.ArrayElement([GypsumSheathing, "Plywood, Sheathing"]), random.ArrayElement([Gypsum, GypsumTypeX]));
        var board = new ConstructionLayer(InteriorFinish, GypsumBoard, random.ArrayElement([Gypsum, GypsumTypeX]));

        return random.WeightedRandom(["CMU", "Mtl. Stud", "Wood Stud", "Concrete", "CLT"], [0.35f, 0.3f, 0.1f, 0.15f, 0.1f]) switch
        {
            "CMU" => ([barrier, new ConstructionLayer(Structure, MasonryUnits, random.ArrayElement(MasonryWidths[1..])), board], "CMU"),
            "Mtl. Stud" => ([barrier, sheathing, new ConstructionLayer(Structure, MetalStud, random.ArrayElement(MetalStuds[1..])), retarder, board], "Mtl. Stud"),
            "Wood Stud" => ([barrier, sheathing, new ConstructionLayer(Structure, WoodStud, random.ArrayElement(WoodStuds)), retarder, board], "Wood Stud"),
            "Concrete" => ([barrier, new ConstructionLayer(Structure, CastConcrete, random.ArrayElement([150d, 200, 250]))], "Concrete"),
            _ => ([barrier, new ConstructionLayer(Structure, CrossLaminatedTimber, random.ArrayElement([105d, 175]))], "CLT")
        };
    }

    private static Construction CreateNamed(string nameFormat, IReadOnlyList<ConstructionLayer> layers)
    {
        return new Construction(string.Format(CultureInfo.InvariantCulture, nameFormat, FormatWidth(layers)), layers);
    }

    private static string FormatWidth(IReadOnlyList<ConstructionLayer> layers)
    {
        return layers.Sum(static layer => layer.WidthMillimeters).ToString("0", CultureInfo.InvariantCulture);
    }
}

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

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Selects the materials of the elements.
/// </summary>
internal static class MaterialSelection
{
    private const string InteriorFace = "Interior";

    private static readonly Dictionary<string, string[]> Materials = new()
    {
        ["Casework"] = ["Oak, White", "Walnut", "Maple", "Birch", "High-Pressure Laminate, Graphite"],
        ["Doors"] = ["Oak, White", "Walnut", "Maple", "Ash", "Steel, Galvanized", "Paint, RAL 9016 Traffic White", "Paint, RAL 9010 Pure White"],
        ["Ducts"] = ["Steel, Galvanized"],
        ["Electrical Fixtures"] = ["Stainless Steel, Brushed", "Paint, RAL 9016 Traffic White"],
        ["Furniture"] = ["Fabric, Charcoal", "Fabric, Burgundy", "Fabric, Teal", "Leather, Cognac", "Oak, White", "Walnut", "Birch", "High-Pressure Laminate, Teak"],
        ["Generic Models"] = ["Stainless Steel, Brushed", "Steel, Galvanized", "Concrete, Precast"],
        ["Lighting Fixtures"] = ["Aluminum, Anodized", "Glass, Frosted", "Paint, RAL 9016 Traffic White"],
        ["Parking"] = ["Asphalt"],
        ["Planting"] = ["Topsoil", "Grass"],
        ["Plumbing Fixtures"] = ["Ceramic Tile, White", "Stainless Steel, Brushed"],
        ["Specialty Equipment"] = ["Stainless Steel, Brushed", "Steel, Galvanized", "Weathering Steel"],
        ["Windows"] = ["Aluminum, Anodized", "Powder Coat, RAL 7016 Anthracite Grey", "Oak, White"]
    };

    private static readonly HashSet<string> UsedMaterials =
    [
        .. WallConstructions.All.Concat(FloorConstructions.All).SelectMany(static construction => construction.Layers).Select(static layer => layer.Material),
        .. SampleCategory.All.SelectMany(static category => category.TypeNames).SelectMany(GetPanelMaterials),
        .. SampleCategory.All.Where(static category => category.Name.StartsWith("Structural", StringComparison.Ordinal)).SelectMany(static category => category.TypeNames).Select(GetStructuralMaterial),
        .. Materials.Values.SelectMany(static materials => materials),
        "Aluminum, Anodized",
        "Glass, Low-E"
    ];

    /// <summary>
    ///     Selects the names of the materials.
    /// </summary>
    /// <param name="element">The element or the type.</param>
    /// <returns>The names without repetitions, the exterior or the main material first.</returns>
    public static IReadOnlyList<string> GetNames(SampleElement element)
    {
        return element.Category.Name switch
        {
            "Walls" when WallConstructions.Find(element.Name)!.Kind is ConstructionKind.Curtain => ["Glass, Clear Glazing", "Aluminum, Anodized"],
            "Walls" or "Floors" => [.. WallStructure.GetLayers(element.Name).Select(static layer => layer.Material).Distinct()],
            "Curtain Panels" => GetPanelMaterials(element.Name),
            "Structural Columns" or "Structural Framing" => [GetStructuralMaterial(element.Name)],
            _ when Materials.TryGetValue(element.Category.Name, out var materials) => SelectMaterials(element, materials),
            _ => []
        };
    }

    /// <summary>
    ///     Determines whether an element or a type of the project uses a material.
    /// </summary>
    /// <param name="name">The name of the material.</param>
    /// <returns><see langword="true" /> if the project uses the material; otherwise, <see langword="false" />.</returns>
    public static bool IsUsed(string name)
    {
        return UsedMaterials.Contains(name);
    }

    /// <summary>
    ///     Returns the name of the material of a structural type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The concrete, or the steel of the section.</returns>
    public static string GetStructuralMaterial(string typeName)
    {
        return typeName.StartsWith("Concrete", StringComparison.Ordinal) ? BuildingMaterials.CastConcrete
            : typeName.StartsWith("HSS", StringComparison.Ordinal) ? "Steel, ASTM A500"
            : "Steel, ASTM A992";
    }

    /// <summary>
    ///     Finds the material of a face.
    /// </summary>
    /// <param name="element">The element with the face.</param>
    /// <param name="faceName">The name of the face.</param>
    /// <returns>The material of the first or the last layer, or <see langword="null" /> if the element has no materials.</returns>
    public static SampleElement? FindMaterial(SampleElement element, string faceName)
    {
        return GetNames(element) is { Count: > 0 } names ? element.Document.FindMaterial(faceName == InteriorFace ? names[^1] : names[0]) : null;
    }

    private static IReadOnlyList<string> GetPanelMaterials(string typeName)
    {
        return typeName switch
        {
            "Glazed" => ["Glass, Clear Glazing"],
            "Solid" => ["Aluminum Composite Panel, Silver"],
            _ => []
        };
    }

    /// <summary>
    ///     Selects one material for each instance of a family, and the glass of a window.
    /// </summary>
    private static IReadOnlyList<string> SelectMaterials(SampleElement element, string[] materials)
    {
        var material = element.CreateRandom("Material").ArrayElement(materials);

        return element.Category.Name == "Windows" || element.Name.Contains("Glass", StringComparison.Ordinal) ? [material, "Glass, Low-E"] : [material];
    }
}

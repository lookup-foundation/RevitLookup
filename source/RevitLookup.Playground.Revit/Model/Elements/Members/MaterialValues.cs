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
using Bogus;
using RevitLookup.Playground.Revit.Model.Constructions;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the members of a material.
/// </summary>
internal static class MaterialValues
{
    private const string SolidPattern = "Solid fill";

    /// <summary>
    ///     The classes of the materials that a structural calculation uses.
    /// </summary>
    private static readonly string[] StructuralClasses = ["Concrete", "Masonry", "Metal", "Wood"];

    /// <summary>
    ///     The classes of the materials without a thickness.
    /// </summary>

    /// <summary>
    ///     Finds the pattern of a material.
    /// </summary>
    /// <param name="element">The material.</param>
    /// <param name="place">The place that shows the pattern, for example <c>CutForeground</c>.</param>
    /// <returns>The pattern, or <see langword="null" /> if the material has none.</returns>
    public static ProjectElement? FindPattern(SampleElement element, string place)
    {
        var random = element.CreateRandom($"{place}PatternId");

        return ProjectElement.GetPattern(element.Document, GetPatternName(BuildingMaterials.All[element.Index].Class)).OrNull(random.Faker, place == "CutForeground" ? 0.2f : 0.4f);
    }

    /// <summary>
    ///     Selects the color of a pattern.
    /// </summary>
    /// <param name="element">The material.</param>
    /// <param name="place">The place that shows the pattern.</param>
    /// <returns>A darker color of the material, or an invalid color if the material has no pattern.</returns>
    public static Color GetPatternColor(SampleElement element, string place)
    {
        return FindPattern(element, place) is null ? Color.InvalidColorValue : new Color(Darken(BuildingMaterials.All[element.Index].Color));
    }

    /// <summary>
    ///     Finds the structural properties of a material.
    /// </summary>
    /// <param name="element">The material.</param>
    /// <returns>The properties, or <see langword="null" /> if the material has none.</returns>
    public static ProjectElement? FindStructuralAsset(SampleElement element)
    {
        var random = element.CreateRandom("StructuralAssetId");

        return StructuralClasses.Contains(BuildingMaterials.All[element.Index].Class) ? ProjectElement.GetAsset(element, "Structural").OrNull(random.Faker, 0.25f) : null;
    }

    private static string GetPatternName(string materialClass)
    {
        return materialClass switch
        {
            "Brick" or "Masonry" => "Brick 215 x 65",
            "Concrete" or "Stone" => "Concrete",
            "Gypsum" or "Plaster" => "Gypsum - Plaster",
            "Wood" => "Wood 1",
            "Metal" => "Diagonal crosshatch",
            "Insulation" or "Earth" => "Sand - Dense",
            "Textile" or "Plastic" or "Ceramic" => "Vertical 150",
            _ => SolidPattern
        };
    }

    /// <summary>
    ///     Computes the color of the lines on a surface. Its components are a half of the original ones.
    /// </summary>
    private static string Darken(string color)
    {
        var components = Convert.FromHexString(color.AsSpan(1)).Select(static component => component / 2);

        return $"#{string.Concat(components.Select(static component => component.ToString("X2", CultureInfo.InvariantCulture)))}";
    }
}

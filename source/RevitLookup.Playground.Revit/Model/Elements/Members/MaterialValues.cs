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
using static RevitLookup.Playground.Revit.Model.SampleValues;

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
    private static readonly string[] SurfaceClasses = ["Membrane", "Paint", "Textile"];

    /// <summary>
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="element">The element of the material.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleElement element, string memberName)
    {
        var material = BuildingMaterials.All[element.Index];

        return memberName switch
        {
            "MaterialClass" or "MaterialCategory" => material.Class,
            "Transparency" => material.Transparency,
            // Revit limits the shininess to 128 and the smoothness to 100
            "Shininess" => material.IsGlossy ? element.CreateRandom(memberName).Int(96, 128) : element.CreateRandom(memberName).Int(0, 64),
            "Smoothness" => material.IsGlossy ? element.CreateRandom(memberName).Int(70, 100) : element.CreateRandom(memberName).Int(0, 50),
            "UseRenderAppearanceForShading" => element.CreateRandom(memberName).Bool(0.4f),
            "AppearanceAssetId" => ElementId(ProjectElement.CreateAsset(element, "Appearance")),
            "StructuralAssetId" => ElementId(StructuralClasses.Contains(material.Class) ? FindAsset(element, "Structural", 0.25f) : null),
            "ThermalAssetId" => ElementId(SurfaceClasses.Contains(material.Class) ? null : FindAsset(element, "Thermal", 0.2f)),
            "EmbodiedCarbonAssetId" => ElementId(FindAsset(element, "Embodied Carbon", 0.8f)),
            "SurfaceForegroundPatternId" => ElementId(FindPattern(element, "SurfaceForeground", 0.4f)),
            "SurfaceForegroundPatternColor" => FindPattern(element, "SurfaceForeground", 0.4f) is null ? NullColor : Color(Darken(material.Color)),
            "SurfaceBackgroundPatternId" => ElementId(FindPattern(element, "SurfaceBackground", 0.9f)),
            "SurfaceBackgroundPatternColor" => FindPattern(element, "SurfaceBackground", 0.9f) is null ? NullColor : Color(material.Color),
            "CutForegroundPatternId" => ElementId(FindPattern(element, "CutForeground", 0.2f)),
            "CutForegroundPatternColor" => FindPattern(element, "CutForeground", 0.2f) is null ? NullColor : Color(Darken(material.Color)),
            "CutBackgroundPatternId" => ElementId(FindPattern(element, "CutBackground", 0.7f)),
            "CutBackgroundPatternColor" => FindPattern(element, "CutBackground", 0.7f) is null ? NullColor : Color(material.Color),
            _ => default(SampleValue?)
        };
    }

    private static ProjectElement? FindAsset(SampleElement element, string kind, float nullWeight)
    {
        var random = element.CreateRandom($"{kind}AssetId");

        return ProjectElement.CreateAsset(element, kind).OrNull(random.Faker, nullWeight);
    }

    /// <summary>
    ///     Selects a fill pattern. A background has a solid fill.
    /// </summary>
    private static ProjectElement? FindPattern(SampleElement element, string place, float nullWeight)
    {
        var random = element.CreateRandom($"{place}PatternId");
        var name = place.EndsWith("Background", StringComparison.Ordinal) ? SolidPattern : GetPatternName(BuildingMaterials.All[element.Index].Class);

        return ProjectElement.CreatePattern(element.Document, name).OrNull(random.Faker, nullWeight);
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

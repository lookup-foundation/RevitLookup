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

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the members of a category.
/// </summary>
internal static class CategoryValues
{
    private static readonly string[] LineColors = ["#000000", "#404040", "#7F7F7F", "#0000FF", "#800000", "#008000"];

    /// <summary>
    ///     The categories whose elements have layers or a common material.
    /// </summary>
    private static readonly Dictionary<string, string> Materials = new()
    {
        ["Walls"] = "Plaster",
        ["Floors"] = "Concrete, Cast-in-Place",
        ["Doors"] = "Oak, White",
        ["Windows"] = "Glass, Clear Glazing",
        ["Ducts"] = "Steel, Galvanized",
        ["Structural Columns"] = "Concrete, Cast-in-Place"
    };

    /// <summary>
    ///     Selects the color of the lines in the views.
    /// </summary>
    /// <param name="category">The category.</param>
    /// <returns>The color, or <see langword="null" /> if the category has none.</returns>
    public static Color? GetLineColor(SampleCategory category)
    {
        var random = SampleRandom.Create($"Category/{category.Name}/LineColor");

        return new Color(random.WeightedRandom(LineColors, [0.6f, 0.1f, 0.1f, 0.1f, 0.05f, 0.05f])).OrNull(random.Faker, 0.2f);
    }

    /// <summary>
    ///     Finds the material of the elements without their own material.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <param name="category">The category.</param>
    /// <returns>The material, or <see langword="null" /> if the category has none.</returns>
    public static SampleElement? FindMaterial(SampleDocument document, SampleCategory category)
    {
        return Materials.TryGetValue(category.Name, out var name) ? document.FindMaterial(name) : null;
    }
}

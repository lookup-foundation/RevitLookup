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

using static RevitLookup.Playground.Revit.Model.SampleValues;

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
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="document">The document with the category.</param>
    /// <param name="category">The category.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleDocument document, SampleCategory category, string memberName)
    {
        var material = Materials.TryGetValue(category.Name, out var name) ? document.FindMaterial(name) : null;

        return memberName switch
        {
            "Name" => category.Name,
            "BuiltInCategory" => Enumeration(category.BuiltInCategory),
            "Id" => new SampleObject("Autodesk.Revit.DB.ElementId", category.BuiltInCategory),
            "CategoryType" => Enumeration(category.Name is "Grids" or "Levels" ? "Annotation" : "Model"),
            "Material" => Object(material),
            "MaterialId" => ElementId(material),
            "HasMaterialQuantities" => category.HasLevel && category.Name is not ("Rooms" or "Parking"),
            "LineColor" => Color(SampleRandom.Create($"Category/{category.Name}/{memberName}").WeightedRandom(LineColors, [0.6f, 0.1f, 0.1f, 0.1f, 0.05f, 0.05f])),
            "Parent" => NullObject,
            "IsVisibleInUI" or "IsValid" or "AllowsBoundParameters" => true,
            "IsCuttable" => category.Name is "Walls" or "Floors" or "Doors" or "Windows" or "Curtain Panels" or "Casework" or "Structural Columns" or "Structural Framing" or "Generic Models",
            "CanAddSubcategory" or "canAddSubcategory" => category.HasLevel && category.Name != "Rooms",
            "IsTagCategory" or "IsReadOnly" => false,
            _ => default(SampleValue?)
        };
    }
}

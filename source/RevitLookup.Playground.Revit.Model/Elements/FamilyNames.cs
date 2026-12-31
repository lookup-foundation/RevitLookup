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

using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Constructions;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Finds the families of the types.
/// </summary>
internal static class FamilyNames
{
    /// <summary>
    ///     Returns the name of a family.
    /// </summary>
    /// <param name="category">The category of the type.</param>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The system family, or the name of the type without its size for a loaded family.</returns>
    public static string Get(SampleCategory category, string typeName)
    {
        return category.Name switch
        {
            "Walls" => $"{WallConstructions.Find(typeName)!.Kind} Wall",
            "Floors" => "Floor",
            "Ducts" => typeName == DuctLayout.RoundType ? "Round Duct" : "Rectangular Duct",
            "Curtain Panels" => "System Panel",
            _ => RemoveSize(typeName)
        };
    }

    private static string RemoveSize(string typeName)
    {
        var words = typeName.Split(' ').TakeWhile(static word => !word.Any(char.IsAsciiDigit) && word != "-").ToArray();

        return words.Length == 0 ? typeName : string.Join(' ', words);
    }
}

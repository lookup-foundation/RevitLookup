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
///     Represents a material of the building.
/// </summary>
/// <param name="Name">The name of the material.</param>
/// <param name="Class">The class in the material browser of Revit.</param>
/// <param name="Color">The color in the form <c>#RRGGBB</c>.</param>
internal sealed record BuildingMaterial(string Name, string Class, string Color)
{
    /// <summary>
    ///     Gets or initializes the transparency in percent.
    /// </summary>
    public int Transparency { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the material has a polished surface.
    /// </summary>
    public bool IsGlossy => Class is "Glass" or "Metal" or "Ceramic" or "Liquid";
}

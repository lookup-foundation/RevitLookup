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
///     Represents a layer of a wall type or a floor type.
/// </summary>
/// <param name="Function">The name of the function in the Revit API.</param>
/// <param name="Material">The name of the material.</param>
/// <param name="WidthMillimeters">The thickness. A membrane has the thickness 0.</param>
internal sealed record ConstructionLayer(string Function, string Material, double WidthMillimeters)
{
    public const string Structure = "Structure";
    public const string Substrate = "Substrate";
    public const string Insulation = "Insulation";
    public const string ExteriorFinish = "Finish1";
    public const string InteriorFinish = "Finish2";
    public const string Membrane = "Membrane";

    /// <summary>
    ///     Gets the color of the material.
    /// </summary>
    public string Color => BuildingMaterials.Get(Material).Color;
}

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
public sealed record ConstructionLayer(string Function, string Material, double WidthMillimeters)
{
    /// <summary>
    ///     The function of a layer that supports the other layers.
    /// </summary>
    public const string Structure = "Structure";

    /// <summary>
    ///     The function of a layer that is the base of another layer, for example a gypsum board.
    /// </summary>
    public const string Substrate = "Substrate";

    /// <summary>
    ///     The function of a layer that insulates the construction.
    /// </summary>
    public const string Insulation = "Insulation";

    /// <summary>
    ///     The function of a finish on the exterior side.
    /// </summary>
    public const string ExteriorFinish = "Finish1";

    /// <summary>
    ///     The function of a finish on the interior side.
    /// </summary>
    public const string InteriorFinish = "Finish2";

    /// <summary>
    ///     The function of a layer that stops moisture.
    /// </summary>
    public const string Membrane = "Membrane";
}

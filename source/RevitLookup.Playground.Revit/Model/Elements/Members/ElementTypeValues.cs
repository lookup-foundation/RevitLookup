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

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the types.
/// </summary>
internal static class ElementTypeValues
{
    /// <summary>
    ///     Selects the function of the walls of a type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The function.</returns>
    public static WallFunction GetWallFunction(string typeName)
    {
        return typeName switch
        {
            _ when typeName.StartsWith("Interior - Shaft", StringComparison.Ordinal) => WallFunction.Coreshaft,
            _ when typeName.StartsWith("Interior", StringComparison.Ordinal) => WallFunction.Interior,
            _ when typeName.StartsWith("Foundation", StringComparison.Ordinal) => WallFunction.Foundation,
            _ when typeName.StartsWith("Retaining", StringComparison.Ordinal) => WallFunction.Retaining,
            _ => WallFunction.Exterior
        };
    }
}

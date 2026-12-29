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

namespace RevitLookup.Selection;

/// <summary>
///     Selects the references to geometry that the emulated version can select.
/// </summary>
/// <remarks>The sample classes have one framework for all versions, and the symbols of the product exclude no code for Revit 2022.</remarks>
internal static class GeometryReferences
{
    private const int GeometrySelectionVersion = 2023;

    /// <summary>
    ///     Finds the references of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The references, or an empty list before Revit 2023.</returns>
    public static IReadOnlyList<Reference> Find(object value)
    {
        return RevitContext.Session!.RevitVersion >= GeometrySelectionVersion ? Descriptors.Geometry.GeometryReferences.Find(value) : [];
    }
}

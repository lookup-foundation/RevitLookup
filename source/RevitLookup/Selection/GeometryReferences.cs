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

#if REVIT2023_OR_GREATER
namespace RevitLookup.Selection;

/// <summary>
///     Finds the references that select geometry in a view.
/// </summary>
internal static class GeometryReferences
{
    /// <summary>
    ///     Finds the references of an object.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The references that Revit has for the parts of the geometry, or <see langword="null" /> if the object is no geometry.</returns>
    public static IReadOnlyList<Reference>? Find(object value)
    {
        IEnumerable<Reference?>? references = value switch
        {
            Reference reference => [reference],
            Curve curve => [curve.Reference],
            CurveLoop curveLoop => curveLoop.Select(static curve => curve.Reference),
            Edge edge => [edge.Reference],
            Face face => [face.Reference],
            Solid solid => solid.Faces.Cast<Face>().Select(static face => face.Reference),
            _ => null
        };

        return references?.OfType<Reference>().ToArray();
    }
}
#endif

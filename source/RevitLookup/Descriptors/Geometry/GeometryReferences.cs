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
using Autodesk.Revit.DB;

namespace RevitLookup.Descriptors.Geometry;

/// <summary>
///     Returns the references that select geometry in a view.
/// </summary>
/// <remarks>A reference is <see langword="null" /> if Revit has none for a part of the geometry.</remarks>
internal static class GeometryReferences
{
    /// <summary>
    ///     Returns the reference itself.
    /// </summary>
    /// <param name="reference">The reference.</param>
    /// <returns>The reference.</returns>
    public static IEnumerable<Reference?> GetReferences(Reference reference)
    {
        return [reference];
    }

    /// <summary>
    ///     Returns the reference to a curve.
    /// </summary>
    /// <param name="curve">The curve.</param>
    /// <returns>The reference.</returns>
    public static IEnumerable<Reference?> GetReferences(Curve curve)
    {
        return [curve.Reference];
    }

    /// <summary>
    ///     Returns the references to the curves of a loop.
    /// </summary>
    /// <param name="curveLoop">The loop.</param>
    /// <returns>The references.</returns>
    public static IEnumerable<Reference?> GetReferences(CurveLoop curveLoop)
    {
        return curveLoop.Select(static curve => curve.Reference);
    }

    /// <summary>
    ///     Returns the reference to an edge.
    /// </summary>
    /// <param name="edge">The edge.</param>
    /// <returns>The reference.</returns>
    public static IEnumerable<Reference?> GetReferences(Edge edge)
    {
        return [edge.Reference];
    }

    /// <summary>
    ///     Returns the reference to a face.
    /// </summary>
    /// <param name="face">The face.</param>
    /// <returns>The reference.</returns>
    public static IEnumerable<Reference?> GetReferences(Face face)
    {
        return [face.Reference];
    }

    /// <summary>
    ///     Returns the references to the faces of a solid.
    /// </summary>
    /// <param name="solid">The solid.</param>
    /// <returns>The references.</returns>
    public static IEnumerable<Reference?> GetReferences(Solid solid)
    {
        return solid.Faces.Cast<Face>().Select(static face => face.Reference);
    }

    /// <summary>
    ///     Finds the references that select an object of any type.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The references, or an empty list if Revit can't select the object.</returns>
    public static IReadOnlyList<Reference> Find(object value)
    {
        var references = value switch
        {
            Reference reference => GetReferences(reference),
            Curve curve => GetReferences(curve),
            CurveLoop curveLoop => GetReferences(curveLoop),
            Edge edge => GetReferences(edge),
            Face face => GetReferences(face),
            Solid solid => GetReferences(solid),
            Element element => [new Reference(element)],
            Subelement subelement => [subelement.GetReference()],
            _ => []
        };

        return [..references.OfType<Reference>()];
    }
}
#endif

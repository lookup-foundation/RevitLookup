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
///     Represents the part of a model that a reference selects.
/// </summary>
/// <param name="ElementId">The ID of the element in the document of the window.</param>
/// <param name="LinkedElementId">The ID of the element in the linked document, or -1 for an element of the document itself.</param>
/// <param name="Geometry">The stable representation of a subelement or geometry, or <see langword="null" /> for a whole element.</param>
internal readonly record struct ReferenceKey(long ElementId, long LinkedElementId, string? Geometry)
{
    /// <summary>
    ///     Creates the key of a selected part of a model.
    /// </summary>
    /// <param name="value">The ID of an element, or a <see cref="Reference" />.</param>
    /// <param name="document">The document of the window.</param>
    /// <returns>The key.</returns>
    public static ReferenceKey Create(object value, Document document)
    {
        if (value is not Reference reference)
        {
            return new ReferenceKey(((ElementId)value).ToLong(), Autodesk.Revit.DB.ElementId.InvalidElementId.ToLong(), Geometry: null);
        }

        var isElement = reference.ElementReferenceType is ElementReferenceType.REFERENCE_TYPE_NONE;

        return new ReferenceKey(reference.ElementId.ToLong(), reference.LinkedElementId.ToLong(), isElement ? null : reference.ConvertToStableRepresentation(document));
    }
}

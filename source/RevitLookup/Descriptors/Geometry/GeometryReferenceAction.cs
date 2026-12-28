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
using RevitLookup.Descriptors.Actions;

namespace RevitLookup.Descriptors.Geometry;

/// <summary>
///     Represents the base class of a command that finds geometry in the model by its references.
/// </summary>
/// <typeparam name="T">The type of the geometry.</typeparam>
/// <param name="getReferences">A function that returns the references of the geometry. A reference is <see langword="null" /> if Revit has none for a part of the geometry.</param>
internal abstract class GeometryReferenceAction<T>(Func<T, IEnumerable<Reference?>> getReferences) : DescriptorAction<T, Document> where T : notnull
{
    /// <inheritdoc />
    protected sealed override bool CanExecute(T geometry, Document? document)
    {
        return document is { IsLinked: false } && getReferences(geometry).Any(static reference => reference is not null);
    }

    /// <summary>
    ///     Returns the references that exist.
    /// </summary>
    protected Reference[] GetReferences(T geometry)
    {
        return [.. getReferences(geometry).OfType<Reference>()];
    }
}
#endif

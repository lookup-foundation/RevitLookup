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
using Autodesk.Revit.UI;

namespace RevitLookup.Descriptors.Geometry;

/// <summary>
///     Selects geometry in the window of its document.
/// </summary>
/// <typeparam name="T">The type of the geometry.</typeparam>
/// <param name="getReferences">A function that returns the references of the geometry.</param>
internal sealed class SelectReferencesAction<T>(Func<T, IEnumerable<Reference?>> getReferences) : GeometryReferenceAction<T>(getReferences) where T : notnull
{
    /// <inheritdoc />
    public override string Id => "select";

    /// <inheritdoc />
    public override string Name => "Select in Revit";

    /// <inheritdoc />
    public override string Shortcut => "F6";

    /// <inheritdoc />
    protected override IReadOnlyList<object> Execute(T geometry, Document? document)
    {
        using var uiDocument = new UIDocument(document);
        uiDocument.Selection.SetReferences(GetReferences(geometry));

        return [];
    }
}
#endif

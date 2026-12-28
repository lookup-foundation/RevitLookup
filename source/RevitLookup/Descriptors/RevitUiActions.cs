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

using Autodesk.Revit.DB;
using RevitLookup.Descriptors.Actions;
using RevitLookup.Descriptors.Commands;
using RevitLookup.Descriptors.Elements;
#if REVIT2023_OR_GREATER
using RevitLookup.Descriptors.Geometry;
#endif

namespace RevitLookup.Descriptors;

/// <summary>
///     Represents the commands that require the interface of Revit.
/// </summary>
internal static class RevitUiActions
{
    /// <summary>
    ///     Gets the commands of the types of <c>RevitAPI.dll</c> and <c>RevitAPIUI.dll</c>.
    /// </summary>
    public static ActionMap<Document> Default { get; } = new ActionMapBuilder<Document>()
        .Add(new SelectElementAction())
        .Add(new ShowElementAction())
        .Add(new RunInRevitAction())
#if REVIT2023_OR_GREATER
        .Add(new SelectReferencesAction<Reference>(GetReferences))
        .Add(new SelectReferencesAction<Curve>(GetReferences))
        .Add(new ShowReferencesAction<Curve>(GetReferences))
        .Add(new SelectReferencesAction<CurveLoop>(GetReferences))
        .Add(new ShowReferencesAction<CurveLoop>(GetReferences))
        .Add(new SelectReferencesAction<Edge>(GetReferences))
        .Add(new ShowReferencesAction<Edge>(GetReferences))
        .Add(new SelectReferencesAction<Face>(GetReferences))
        .Add(new ShowReferencesAction<Face>(GetReferences))
        .Add(new SelectReferencesAction<Solid>(GetReferences))
        .Add(new ShowReferencesAction<Solid>(GetReferences))
#endif
        .Build();
#if REVIT2023_OR_GREATER

    private static IEnumerable<Reference?> GetReferences(Reference reference)
    {
        return [reference];
    }

    private static IEnumerable<Reference?> GetReferences(Curve curve)
    {
        return [curve.Reference];
    }

    private static IEnumerable<Reference?> GetReferences(CurveLoop curveLoop)
    {
        return curveLoop.Select(static curve => curve.Reference);
    }

    private static IEnumerable<Reference?> GetReferences(Edge edge)
    {
        return [edge.Reference];
    }

    private static IEnumerable<Reference?> GetReferences(Face face)
    {
        return [face.Reference];
    }

    private static IEnumerable<Reference?> GetReferences(Solid solid)
    {
        return solid.Faces.Cast<Face>().Select(static face => face.Reference);
    }
#endif
}

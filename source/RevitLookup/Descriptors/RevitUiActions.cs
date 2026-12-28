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
        .Add(new SelectReferencesAction<Reference>(GeometryReferences.GetReferences))
        .Add(new SelectReferencesAction<Curve>(GeometryReferences.GetReferences))
        .Add(new ShowReferencesAction<Curve>(GeometryReferences.GetReferences))
        .Add(new SelectReferencesAction<CurveLoop>(GeometryReferences.GetReferences))
        .Add(new ShowReferencesAction<CurveLoop>(GeometryReferences.GetReferences))
        .Add(new SelectReferencesAction<Edge>(GeometryReferences.GetReferences))
        .Add(new ShowReferencesAction<Edge>(GeometryReferences.GetReferences))
        .Add(new SelectReferencesAction<Face>(GeometryReferences.GetReferences))
        .Add(new ShowReferencesAction<Face>(GeometryReferences.GetReferences))
        .Add(new SelectReferencesAction<Solid>(GeometryReferences.GetReferences))
        .Add(new ShowReferencesAction<Solid>(GeometryReferences.GetReferences))
#endif
        .Build();
}

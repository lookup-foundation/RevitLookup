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

using RevitLookup.Descriptors.Actions;
using RevitLookup.Descriptors.Commands;
using RevitLookup.Descriptors.Documents;
using RevitLookup.Descriptors.Elements;
using RevitLookup.Descriptors.Geometry;

namespace RevitLookup.Descriptors;

/// <summary>
///     Selects the commands of the sample classes.
/// </summary>
internal static class AddinActions
{
    private const int GeometrySelectionVersion = 2023;

    private static readonly ActionMap<Document> ElementActions = new ActionMapBuilder<Document>()
        .Add(new SelectElementAction())
        .Add(new ShowElementAction())
        .Add(new RunInRevitAction())
        .Add(new DeleteElementAction())
        .Add(new CheckModelAction())
        .Add(new CheckRuleAction())
        .Build();

    private static readonly ActionMap<Document> GeometryActions = new ActionMapBuilder<Document>()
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
        .Build();

    private static readonly ActionMap<Document> AllActions = ActionMap<Document>.Combine(ElementActions, GeometryActions);

    /// <summary>
    ///     Gets the commands of the emulated version.
    /// </summary>
    public static ActionMap<Document> Default => RevitContext.Session!.RevitVersion >= GeometrySelectionVersion ? AllActions : ElementActions;
}

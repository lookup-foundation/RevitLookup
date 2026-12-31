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

using Autodesk.Revit.UI;
using RevitLookup.Backend.Inspection.Actions;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Runs the commands of the ribbon and the rules of the performance adviser in the emulated Revit.
/// </summary>
/// <param name="session">The session of the emulated Revit.</param>
internal sealed class EmulatedActions(SampleSession session) : IRevitActions<Document>
{
    /// <inheritdoc />
    public RevitActionKind? GetKind(object value)
    {
        return value switch
        {
            RevitCommandId => RevitActionKind.RunInRevit,
            PerformanceAdviser or PerformanceAdviserRuleId => RevitActionKind.CheckModel,
            _ => null
        };
    }

    /// <inheritdoc />
    public bool CanRun(object value, Document? document)
    {
        return value switch
        {
            RevitCommandId => true,
            PerformanceAdviserRuleId ruleId => document is not null && PerformanceAdviser.GetPerformanceAdviser().IsRuleEnabled(ruleId),
            _ => document is not null
        };
    }

    /// <inheritdoc />
    public IReadOnlyList<object> Run(object value, Document? document)
    {
        switch (value)
        {
            case RevitCommandId:
                session.PostCommand();
                return [];
            case PerformanceAdviserRuleId ruleId:
                return [..PerformanceAdviser.GetPerformanceAdviser().ExecuteRules(document, [ruleId])];
            default:
                return [..((PerformanceAdviser)value).ExecuteAllRules(document)];
        }
    }
}

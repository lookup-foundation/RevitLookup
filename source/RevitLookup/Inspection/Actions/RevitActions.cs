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

namespace RevitLookup.Inspection.Actions;

/// <summary>
///     Runs the posted commands and the rules of the performance adviser.
/// </summary>
internal sealed class RevitActions : IRevitActions<Document>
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
            RevitCommandId commandId => RevitContext.UiApplication.CanPostCommand(commandId),
            PerformanceAdviserRuleId ruleId => document is not null && IsEnabled(ruleId),
            _ => document is not null
        };
    }

    /// <inheritdoc />
    public IReadOnlyList<object> Run(object value, Document? document)
    {
        switch (value)
        {
            case RevitCommandId commandId:
                RevitContext.UiApplication.PostCommand(commandId);
                return [];
            case PerformanceAdviserRuleId ruleId:
                return [..PerformanceAdviser.GetPerformanceAdviser().ExecuteRules(document, [ruleId])];
            default:
                return [..((PerformanceAdviser)value).ExecuteAllRules(document)];
        }
    }

    private static bool IsEnabled(PerformanceAdviserRuleId ruleId)
    {
        var adviser = PerformanceAdviser.GetPerformanceAdviser();
        return adviser.GetAllRuleIds().Contains(ruleId) && adviser.IsRuleEnabled(ruleId);
    }
}

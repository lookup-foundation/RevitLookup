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

namespace RevitLookup.Descriptors.Documents;

/// <summary>
///     Runs one rule of the performance adviser and returns the problems that it found.
/// </summary>
internal sealed class CheckRuleAction : DescriptorAction<PerformanceAdviserRuleId, Document>
{
    /// <inheritdoc />
    public override string Id => "checkModel";

    /// <inheritdoc />
    public override string Name => "Check the Model";

    /// <inheritdoc />
    protected override bool CanExecute(PerformanceAdviserRuleId ruleId, Document? document)
    {
        var adviser = PerformanceAdviser.GetPerformanceAdviser();
        return document is not null && adviser.GetAllRuleIds().Contains(ruleId) && adviser.IsRuleEnabled(ruleId);
    }

    /// <inheritdoc />
    protected override IReadOnlyList<object> Execute(PerformanceAdviserRuleId ruleId, Document? document)
    {
        return [.. PerformanceAdviser.GetPerformanceAdviser().ExecuteRules(document, [ruleId])];
    }
}

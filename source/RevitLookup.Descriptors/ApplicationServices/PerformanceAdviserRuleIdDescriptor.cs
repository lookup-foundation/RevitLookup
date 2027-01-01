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

namespace RevitLookup.Descriptors.ApplicationServices;

internal sealed class PerformanceAdviserRuleIdDescriptor : Descriptor, IDescriptorAnnotator
{
    private readonly PerformanceAdviserRuleId _ruleId;
    private readonly bool _isRegistered;

    public PerformanceAdviserRuleIdDescriptor(PerformanceAdviserRuleId ruleId)
    {
        var adviser = PerformanceAdviser.GetPerformanceAdviser();
        _ruleId = ruleId;
        _isRegistered = adviser.GetAllRuleIds().Contains(ruleId);
        Name = _isRegistered ? adviser.GetRuleName(ruleId) : ruleId.Guid.ToString();
    }

    /// <inheritdoc />
    public override IReadOnlyList<string> Aliases => [_ruleId.Guid.ToString()];

    /// <inheritdoc />
    public string? RowText => _isRegistered && !PerformanceAdviser.GetPerformanceAdviser().IsRuleEnabled(_ruleId) ? "Off" : null;

    /// <inheritdoc />
    public string? Summary => _isRegistered ? PerformanceAdviser.GetPerformanceAdviser().GetRuleDescription(_ruleId) : null;
}

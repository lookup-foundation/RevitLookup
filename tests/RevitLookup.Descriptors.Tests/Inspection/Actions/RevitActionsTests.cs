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

using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Inspection.Actions;

namespace RevitLookup.Descriptors.Tests.Inspection.Actions;

internal sealed class RevitActionsTests : DocumentTest
{
    private readonly RevitActions _actions = new();

    [Test]
    public async Task Run_PerformanceAdviser_ReturnsFailureMessages()
    {
        // Arrange
        var adviser = PerformanceAdviser.GetPerformanceAdviser();

        // Act
        var results = _actions.Run(adviser, Document);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(results).All(static result => result is FailureMessage);
            await Assert.That(_actions.CanRun(adviser, Document)).IsTrue();
            await Assert.That(_actions.CanRun(adviser, document: null)).IsFalse().Because("a rule checks a document");
        }
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CanRun_Rule_ReturnsStateOfRule(bool isEnabled)
    {
        // Arrange
        var adviser = PerformanceAdviser.GetPerformanceAdviser();
        var ruleId = adviser.GetAllRuleIds().First();
        var wasEnabled = adviser.IsRuleEnabled(ruleId);

        // Act
        bool canRun;
        Descriptor descriptor;
        string? rowText;
        try
        {
            adviser.SetRuleEnabled(ruleId, isEnabled);
            canRun = _actions.CanRun(ruleId, Document);
            descriptor = RevitDescriptors.Default.GetDescriptor(ruleId)!;
            rowText = ((IDescriptorAnnotator)descriptor).RowText;
        }
        finally
        {
            adviser.SetRuleEnabled(ruleId, wasEnabled);
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(canRun).IsEqualTo(isEnabled);
            await Assert.That(rowText).IsEqualTo(isEnabled ? null : "Off");
            await Assert.That(descriptor.Name).IsEqualTo(adviser.GetRuleName(ruleId));
        }
    }
}

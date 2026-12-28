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

namespace RevitLookup.Descriptors.Tests.Documents;

internal sealed class CheckModelActionTests : DocumentTest
{
    [Test]
    public async Task Execute_PerformanceAdviser_ReturnsFailureMessages()
    {
        // Arrange
        var adviser = PerformanceAdviser.GetPerformanceAdviser();
        var action = RevitActions.Default.GetActions(adviser).Single();

        // Act
        var results = action.Execute(adviser, Document);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(results).All(static result => result is FailureMessage);
            await Assert.That(action.CanExecute(adviser, Document)).IsTrue();
            await Assert.That(action.CanExecute(adviser, context: null)).IsFalse().Because("a rule checks a document");
        }
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task CanExecute_Rule_ReturnsStateOfRule(bool isEnabled)
    {
        // Arrange
        var adviser = PerformanceAdviser.GetPerformanceAdviser();
        var ruleId = adviser.GetAllRuleIds().First();
        var wasEnabled = adviser.IsRuleEnabled(ruleId);

        // Act
        bool canExecute;
        Descriptor descriptor;
        string? rowText;
        try
        {
            adviser.SetRuleEnabled(ruleId, isEnabled);
            canExecute = RevitActions.Default.GetActions(ruleId).Single().CanExecute(ruleId, Document);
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
            await Assert.That(canExecute).IsEqualTo(isEnabled);
            await Assert.That(rowText).IsEqualTo(isEnabled ? null : "Off");
            await Assert.That(descriptor.Name).IsEqualTo(adviser.GetRuleName(ruleId));
        }
    }
}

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

namespace RevitLookup.Descriptors.Tests.ApplicationServices;

internal sealed class PerformanceAdviserDescriptorTests : DocumentTest
{
    [Test]
    public async Task Decompose_MemberWithIndexOfRule_NamesVariantsByRules()
    {
        // Arrange
        var adviser = PerformanceAdviser.GetPerformanceAdviser();
        var ruleNames = Enumerable.Range(0, adviser.GetNumberOfRules()).Select(adviser.GetRuleName).ToArray();

        // Act
        var variants = ((IEnumerable<IVariant>)Decompose(adviser).GetMembers(nameof(PerformanceAdviser.GetRuleDescription)).Single(static member => member.Value.RawValue is IEnumerable<IVariant>).Value.RawValue!).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(ruleNames).IsNotEmpty();
            await Assert.That(ruleNames.Except(variants.Select(static variant => variant.Description!))).IsEmpty();
            await Assert.That(variants.Select(static variant => variant.Value)).All(static value => value is string);
        }
    }
}

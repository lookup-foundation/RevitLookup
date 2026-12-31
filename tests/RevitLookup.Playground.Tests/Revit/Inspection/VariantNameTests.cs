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
using RevitLookup.Descriptors;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

internal sealed class VariantNameTests
{
    [Test]
    public async Task ForEach_PlainValue_NamesOnlyArgument()
    {
        // Act
        var variants = Variants.ForEnum<DayOfWeek, int>(static day => (int)day);

        // Assert
        await Assert.That(GetNames(variants)).IsEquivalentTo(Enum.GetNames<DayOfWeek>(), CollectionOrdering.Matching);
    }

    [Test]
    public async Task ForEach_ArgumentsWithSameName_HaveDifferentNames()
    {
        // Arrange
        string[] fields = ["Comments", "Mark", "Comments", "Comments (2)", "Comments"];

        // Act
        var variants = Variants.ForEach(fields, static field => field, static field => field.Length);

        // Assert
        await Assert.That(GetNames(variants)).IsEquivalentTo(["Comments", "Mark", "Comments (2)", "Comments (2) (2)", "Comments (3)"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task ForRange_ObjectsWithoutName_HaveIndexes()
    {
        // Act
        var variants = Variants.ForRange("Layer", count: 3, static index => index);

        // Assert
        await Assert.That(GetNames(variants)).IsEquivalentTo(["Layer 0", "Layer 1", "Layer 2"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task ForEnds_Curve_HasStartAndEnd()
    {
        // Act
        var variants = Variants.ForEnds(static end => end);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetNames(variants)).IsEquivalentTo(["Start", "End"], CollectionOrdering.Matching);
            await Assert.That(((IEnumerable<IVariant>)variants).Select(static variant => (int)variant.Value!)).IsEquivalentTo([0, 1], CollectionOrdering.Matching);
        }
    }

    private static IEnumerable<string> GetNames(IVariant variants)
    {
        return ((IEnumerable<IVariant>)variants).Select(static variant => variant.Description!);
    }
}

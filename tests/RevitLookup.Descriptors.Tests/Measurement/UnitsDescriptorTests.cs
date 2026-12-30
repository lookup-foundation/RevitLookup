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

namespace RevitLookup.Descriptors.Tests.Measurement;

internal sealed class UnitsDescriptorTests : DocumentTest
{
    [Test]
    public async Task Decompose_GetFormatOptions_NamesVariantsByLabelsOfSpecs()
    {
        // Arrange
        var units = Document.GetUnits();

        // Act
        var names = Decompose(units).GetVariants(nameof(Units.GetFormatOptions)).Select(static variant => variant.Description!).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(names).Contains(LabelUtils.GetLabelForSpec(SpecTypeId.Length));
            await Assert.That(names).HasDistinctItems();
        }
    }
#if REVIT2022_OR_GREATER

    [Test]
    public async Task Decompose_SpecsWithOneLabel_HaveNamesWithDiscipline()
    {
        // Arrange
        var units = Document.GetUnits();
        var specTypeIds = new[] { SpecTypeId.HvacDensity, SpecTypeId.PipingDensity };

        // Act
        var names = Decompose(units).GetVariants(nameof(Units.GetFormatOptions)).Select(static variant => variant.Description!).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(specTypeIds.Select(LabelUtils.GetLabelForSpec).Distinct()).HasSingleItem();

            foreach (var specTypeId in specTypeIds)
            {
                await Assert.That(names).Contains($"{LabelUtils.GetLabelForSpec(specTypeId)}, {LabelUtils.GetLabelForDiscipline(UnitUtils.GetDiscipline(specTypeId))}");
            }
        }
    }
#endif
}

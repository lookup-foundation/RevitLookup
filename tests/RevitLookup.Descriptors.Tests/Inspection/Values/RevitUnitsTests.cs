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

using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Inspection.Values;

namespace RevitLookup.Descriptors.Tests.Inspection.Values;

internal sealed class RevitUnitsTests : DocumentTest
{
    private readonly RevitUnits _units = new();

    [Test]
    [Arguments(QuantityUnitSystem.UnknownFutureValue)]
    [Arguments(QuantityUnitSystem.Project)]
    [Arguments(QuantityUnitSystem.Metric)]
    public async Task Convert_ParameterOfMetricProject_HasMillimeters(QuantityUnitSystem quantityUnitSystem)
    {
        // Arrange
        var parameter = CreateWall().get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH);

        // Act
        var quantity = CreateConverter(quantityUnitSystem).Convert(parameter.AsDouble(), RevitValues.GetMeasurableSpec(parameter.Definition))!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(quantity.InternalValue).IsEqualTo(10);
            await Assert.That(quantity.Value).IsEqualTo(3048).Within(1e-9);
            await Assert.That(quantity.Unit).IsEqualTo("mm");
            await Assert.That(quantity.Text).IsEqualTo("3048 mm");
        }
    }

    [Test]
    [Arguments(10.0, "10' - 0\"")]
    [Arguments(9.6875, "9' - 8 1/4\"")]
    public async Task Convert_LengthInImperialUnits_HasFeetAndFractionalInches(double feet, string expectedText)
    {
        // Act
        var quantity = CreateConverter(QuantityUnitSystem.Imperial).Convert(feet, QuantityKind.Length);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(quantity.InternalValue).IsEqualTo(feet);
            await Assert.That(quantity.Text).IsEqualTo(expectedText);
        }
    }

    [Test]
    public async Task Convert_AreaVolumeAndAngle_HaveUnitsOfTheSystem()
    {
        // Arrange
        QuantityKind[] kinds = [QuantityKind.Area, QuantityKind.Volume, QuantityKind.Angle];

        // Act
        var metricValues = kinds.Select(kind => Math.Round(CreateConverter(QuantityUnitSystem.Metric).Convert(1, kind).Value, 9));
        var imperialValues = kinds.Select(kind => Math.Round(CreateConverter(QuantityUnitSystem.Imperial).Convert(1, kind).Value, 9));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(metricValues).IsEquivalentTo([0.09290304, 0.028316847, 57.295779513]);
            await Assert.That(imperialValues).IsEquivalentTo([1.0, 1.0, 57.295779513]);
        }
    }

    [Test]
    public async Task Update_NewUnitOfUsedQuantity_ReturnsTrueOnce()
    {
        // Arrange
        CreateConverter(QuantityUnitSystem.Project).Convert(1, QuantityKind.Length);

        // Act
        var isChangedBefore = _units.Update(Document);
        SetUnit(SpecTypeId.Area, UnitTypeId.Hectares);
        var isChangedByArea = _units.Update(Document);
        SetUnit(SpecTypeId.Length, UnitTypeId.Meters);
        var isChangedByLength = _units.Update(Document);
        var isChangedAfter = _units.Update(Document);

        // Assert
        await Assert.That((isChangedBefore, isChangedByArea, isChangedByLength, isChangedAfter)).IsEqualTo((false, false, true, false));
    }

    private QuantityConverter<Document> CreateConverter(QuantityUnitSystem quantityUnitSystem)
    {
        return new QuantityConverter<Document>(_units, Document, quantityUnitSystem);
    }

    private void SetUnit(ForgeTypeId specTypeId, ForgeTypeId unitTypeId)
    {
        Change(() =>
        {
            var units = Document.GetUnits();
            units.SetFormatOptions(specTypeId, new FormatOptions(unitTypeId));
            Document.SetUnits(units);

            return units;
        });
    }
}

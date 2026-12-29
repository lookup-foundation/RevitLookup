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

using RevitLookup.Inspection.Values;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Descriptors.Tests.Inspection;

internal sealed class RevitUnitsTests : DocumentTest
{
    private readonly RevitUnits _units = new();

    [Test]
    [Arguments(UnitSystem.UnknownFutureValue)]
    [Arguments(UnitSystem.Project)]
    [Arguments(UnitSystem.Metric)]
    public async Task Convert_ParameterOfMetricProject_HasMillimeters(UnitSystem unitSystem)
    {
        // Arrange
        var parameter = CreateWall().get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH);

        // Act
        var quantity = _units.CreateConverter(unitSystem, Document).Convert(parameter.AsDouble(), parameter.Definition)!;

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
        var quantity = _units.CreateConverter(UnitSystem.Imperial, Document).Convert(feet, SpecTypeId.Length);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(quantity.InternalValue).IsEqualTo(feet);
            await Assert.That(quantity.Text).IsEqualTo(expectedText);
        }
    }

    [Test]
    [Arguments(UnitSystem.Metric, "30480 mm", "0 mm")]
    [Arguments(UnitSystem.Imperial, "100' - 0\"", "0' - 0\"")]
    public async Task Convert_Point_HasThreeLengths(UnitSystem unitSystem, string expectedCoordinate, string expectedZero)
    {
        // Act
        var coordinates = _units.CreateConverter(unitSystem, Document).Convert(new XYZ(100, 0, 0))!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(coordinates.Select(static coordinate => coordinate.InternalValue)).IsEquivalentTo([100.0, 0.0, 0.0]);
            await Assert.That(coordinates.Select(static coordinate => coordinate.Text)).IsEquivalentTo([expectedCoordinate, expectedZero, expectedZero]);
        }
    }

    [Test]
    public async Task Convert_UnitVector_HasNoUnit()
    {
        // Act
        var coordinates = _units.CreateConverter(UnitSystem.Metric, Document).Convert(new XYZ(1, 1, 1).Normalize());

        // Assert
        await Assert.That(coordinates).IsNull();
    }

    [Test]
    public async Task Convert_AreaVolumeAndAngle_HaveUnitsOfTheSystem()
    {
        // Arrange
        ForgeTypeId[] specTypeIds = [SpecTypeId.Area, SpecTypeId.Volume, SpecTypeId.Angle];

        // Act
        var metricValues = specTypeIds.Select(specTypeId => Math.Round(_units.CreateConverter(UnitSystem.Metric, document: null).Convert(1, specTypeId).Value, 9));
        var imperialValues = specTypeIds.Select(specTypeId => Math.Round(_units.CreateConverter(UnitSystem.Imperial, document: null).Convert(1, specTypeId).Value, 9));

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
        _units.CreateConverter(UnitSystem.Project, Document).Convert(1, SpecTypeId.Length);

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

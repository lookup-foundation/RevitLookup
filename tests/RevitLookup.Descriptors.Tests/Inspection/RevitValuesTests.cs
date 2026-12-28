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

using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Inspection.Values;

namespace RevitLookup.Descriptors.Tests.Inspection;

internal sealed class RevitValuesTests : DocumentTest
{
    [Test]
    public async Task ConvertQuantity_LengthInMetricProject_HasMillimeters()
    {
        // Arrange
        var parameter = CreateWall().get_Parameter(BuiltInParameter.CURVE_ELEM_LENGTH);

        // Act
        var quantity = RevitValues.ConvertQuantity(parameter.AsDouble(), parameter.Definition, Document)!;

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
    public async Task Convert_ValuesWithTheirOwnKind_HaveTheirTexts()
    {
        using (Assert.Multiple())
        {
            await Assert.That(RevitValues.Convert(new XYZ(0, -1, 0.5))).IsEqualTo(new VectorValue { X = 0, Y = -1, Z = 0.5, Text = "0, -1, 0.5" });
            await Assert.That(RevitValues.Convert(new Color(228, 226, 220))).IsEqualTo(new ColorValue { Hex = "#E4E2DC", Text = "#E4E2DC" });
            await Assert.That(RevitValues.Convert(ElementId.InvalidElementId)).IsEqualTo(new InvalidElementIdValue { Text = "-1" });
            await Assert.That(RevitValues.Convert(Color.InvalidColorValue)).IsNull();
            await Assert.That(RevitValues.Convert(Document)).IsNull();
        }
    }

    [Test]
    public async Task Convert_ForgeTypeId_HasTheLabelOfItsKind()
    {
        // Act
        var unit = (ForgeTypeIdValue)RevitValues.Convert(UnitTypeId.Millimeters)!;
        var emptyTypeId = (ForgeTypeIdValue)RevitValues.Convert(new ForgeTypeId())!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(unit.Id).IsEqualTo(UnitTypeId.Millimeters.TypeId);
            await Assert.That(unit.Label).IsEqualTo(LabelUtils.GetLabelForUnit(UnitTypeId.Millimeters));
            await Assert.That(emptyTypeId.Label).IsEmpty();
        }
    }
}

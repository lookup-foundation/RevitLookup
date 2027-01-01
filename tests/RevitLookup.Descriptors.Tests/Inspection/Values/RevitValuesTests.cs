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
using DrawingColor = System.Drawing.Color;

namespace RevitLookup.Descriptors.Tests.Inspection.Values;

internal sealed class RevitValuesTests : DocumentTest
{
    private readonly RevitValues _values = new();

    [Test]
    public async Task ConvertValue_ValuesWithTheirOwnKind_HaveTheirTexts()
    {
        using (Assert.Multiple())
        {
            await Assert.That(_values.GetCoordinates(new XYZ(0, -1, 0.5))).IsEqualTo((0, -1, 0.5, false));
            await Assert.That(_values.GetCoordinates(new XYZ(1, 1, 1).Normalize())!.Value.IsDirection).IsTrue();
            await Assert.That(_values.ConvertValue(new Color(228, 226, 220))).IsEqualTo(new ColorValue { Hex = "#E4E2DC", Text = "#E4E2DC" });
            await Assert.That(_values.ConvertValue(DrawingColor.FromArgb(228, 226, 220))).IsEqualTo(new ColorValue { Hex = "#E4E2DC", Text = "#E4E2DC" });
            await Assert.That(_values.ConvertValue(DrawingColor.FromArgb(128, 228, 226, 220))).IsEqualTo(new ColorValue { Hex = "#80E4E2DC", Text = "#80E4E2DC" });
            await Assert.That(_values.ConvertValue(ElementId.InvalidElementId)).IsEqualTo(new InvalidElementIdValue { Text = "-1" });
            await Assert.That(_values.ConvertValue(Color.InvalidColorValue)).IsNull();
            await Assert.That(_values.ConvertValue(Document)).IsNull();
        }
    }

    [Test]
    public async Task ConvertValue_ForgeTypeId_HasTheLabelOfItsKind()
    {
        // Act
        var unit = (ForgeTypeIdValue)_values.ConvertValue(UnitTypeId.Millimeters)!;
        var emptyTypeId = (ForgeTypeIdValue)_values.ConvertValue(new ForgeTypeId())!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(unit.Id).IsEqualTo(UnitTypeId.Millimeters.TypeId);
            await Assert.That(unit.Label).IsEqualTo(LabelUtils.GetLabelForUnit(UnitTypeId.Millimeters));
            await Assert.That(emptyTypeId.Label).IsEmpty();
        }
    }
}

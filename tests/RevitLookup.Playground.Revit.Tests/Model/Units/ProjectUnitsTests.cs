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

using Autodesk.Revit.DB;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Inspection.Values;
using RevitLookup.Playground.Revit.Model.Units;

namespace RevitLookup.Playground.Revit.Tests.Model.Units;

internal sealed class ProjectUnitsTests
{
    public static IEnumerable<Func<(ProjectUnits, SampleQuantity, QuantityValue)>> GetQuantities()
    {
        yield return static () => (ProjectUnits.Metric, new SampleQuantity(1, QuantityKind.Length), new QuantityValue { Value = 304.8, Unit = "mm", InternalValue = 1, Text = "304.8 mm" });
        yield return static () => (ProjectUnits.Metric, new SampleQuantity(1, QuantityKind.Area), new QuantityValue { Value = 0.09290304, Unit = "m²", InternalValue = 1, Text = "0.09290304 m²" });
        yield return static () => (ProjectUnits.Metric, new SampleQuantity(1, QuantityKind.Volume), new QuantityValue { Value = 0.028316846592, Unit = "m³", InternalValue = 1, Text = "0.028316846592 m³" });
        yield return static () => (ProjectUnits.Metric, new SampleQuantity(Math.PI / 4, QuantityKind.Angle), new QuantityValue { Value = 45, Unit = "°", InternalValue = Math.PI / 4, Text = "45°" });
        yield return static () => (ProjectUnits.Imperial, new SampleQuantity(12.25, QuantityKind.Length), new QuantityValue { Value = 12.25, Unit = "Feet and fractional inches", InternalValue = 12.25, Text = "12' - 3\"" });
        yield return static () => (ProjectUnits.Imperial, new SampleQuantity(2.5, QuantityKind.Area), new QuantityValue { Value = 2.5, Unit = "SF", InternalValue = 2.5, Text = "2.5 SF" });
        yield return static () => (ProjectUnits.Imperial, new SampleQuantity(2.5, QuantityKind.Volume), new QuantityValue { Value = 2.5, Unit = "CF", InternalValue = 2.5, Text = "2.5 CF" });
        yield return static () => (ProjectUnits.Imperial, new SampleQuantity(Math.PI / 4, QuantityKind.Angle), new QuantityValue { Value = 45, Unit = "°", InternalValue = Math.PI / 4, Text = "45°" });
    }

    [Test]
    [MethodDataSource(nameof(GetQuantities))]
    public async Task Convert_Quantity_HasUnitsOfProject(ProjectUnits units, SampleQuantity quantity, QuantityValue expectedValue)
    {
        // Act
        var value = new QuantityConverter(new Autodesk.Revit.DB.Units(units)).Convert(quantity.InternalValue, ProjectUnits.GetSpec(quantity.Kind));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(value.Value).IsEqualTo(expectedValue.Value).Within(1e-12);
            await Assert.That(value with { Value = expectedValue.Value }).IsEqualTo(expectedValue);
        }
    }

    [Test]
    [Arguments(0.0, "0' - 0\"")]
    [Arguments(12.2630208333, "12' - 3 5/32\"")]
    [Arguments(0.65616797900262469, "0' - 7 7/8\"")]
    [Arguments(-0.5, "-0' - 6\"")]
    [Arguments(0.99999, "1' - 0\"")]
    [Arguments(0.0013, "0' - 0\"")]
    [Arguments(-0.0013, "0' - 0\"")]
    [Arguments(0.0014, "0' - 0 1/32\"")]
    [Arguments(0.0417, "0' - 0 1/2\"")]
    public async Task Convert_LengthInImperialUnits_HasShortestFraction(double feet, string expectedText)
    {
        // Act
        var value = new QuantityConverter(new Autodesk.Revit.DB.Units(ProjectUnits.Imperial)).Convert(feet, SpecTypeId.Length);

        // Assert
        await Assert.That(value.Text).IsEqualTo(expectedText);
    }

    [Test]
    [Arguments("2700", 2700)]
    [Arguments("2700 mm", 2700)]
    [Arguments("-12.5mm", -12.5)]
    public async Task TryParse_MetricLength_ReturnsFeet(string text, double expectedMillimeters)
    {
        // Act
        var isParsed = ProjectUnits.Metric.TryParse(text, SpecTypeId.Length, out var length);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isParsed).IsTrue();
            await Assert.That(length).IsEqualTo(expectedMillimeters / 304.8).Within(1e-12);
        }
    }

    [Test]
    [Arguments("12", 12)]
    [Arguments("12' - 3 5/32\"", 12.263020833333334)]
    [Arguments("12'3\"", 12.25)]
    [Arguments("6\"", 0.5)]
    [Arguments("3/4\"", 0.0625)]
    [Arguments("-0' - 6\"", -0.5)]
    public async Task TryParse_ImperialLength_ReturnsFeet(string text, double expectedFeet)
    {
        // Act
        var isParsed = ProjectUnits.Imperial.TryParse(text, SpecTypeId.Length, out var length);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isParsed).IsTrue();
            await Assert.That(length).IsEqualTo(expectedFeet).Within(1e-12);
        }
    }

    [Test]
    [Arguments("")]
    [Arguments("-")]
    [Arguments("tall")]
    [Arguments("1/0\"")]
    public async Task TryParse_OtherTextInImperialUnits_ReturnsFalse(string text)
    {
        // Act
        var isParsed = ProjectUnits.Imperial.TryParse(text, SpecTypeId.Length, out var length);

        // Assert
        await Assert.That((isParsed, length)).IsEqualTo((false, 0d));
    }

    [Test]
    [Arguments("304.8 mm", 1.0)]
    [Arguments("2' 6\"", 2.5)]
    public async Task TryParse_UnitOfText_ReplacesUnitOfProject(string text, double expectedFeet)
    {
        // Act
        var lengths = new[] { ProjectUnits.Metric, ProjectUnits.Imperial }.Select(units => units.TryParse(text, SpecTypeId.Length, out var length) ? length : double.NaN).ToArray();

        // Assert
        await Assert.That(lengths[0]).IsEqualTo(expectedFeet).Within(1e-12);
        await Assert.That(lengths[1]).IsEqualTo(expectedFeet).Within(1e-12);
    }
}

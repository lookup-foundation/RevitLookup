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
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Tests.Inspector.Values;

internal sealed class NumberFormatTests
{
    private static readonly QuantityValue Area = new() { Value = 12.4567, Unit = "m²", InternalValue = 134.0828, Text = "12.4567 m²" };

    [Test]
    [Arguments("0.41010498687664043", null, "0.41010498687664043")]
    [Arguments("0.41010498687664043", 2, "0.41")]
    [Arguments("0.41010498687664043", 15, "0.41010498687664")]
    [Arguments("0.125", 2, "0.13")]
    [Arguments("-0.125", 2, "-0.13")]
    [Arguments("1.996", 2, "2")]
    [Arguments("3000", 2, "3000")]
    [Arguments("0.5", 2, "0.5")]
    [Arguments("0", 2, "0")]
    [Arguments("0.005", 2, "0.01")]
    [Arguments("0.0049", 2, "0.0049")]
    [Arguments("0.0005233832795", 2, "0.00052")]
    [Arguments("-0.001", 2, "-0.001")]
    [Arguments("0.0000485", 2, "4.8E-05")]
    [Arguments("1.5E-07", 6, "1.5E-07")]
    [Arguments("6.123233995736766E-17", 2, "6.1E-17")]
    [Arguments("1.23456E-40", 2, "1.2E-40")]
    [Arguments("0.4321", 0, "0.4")]
    [Arguments("1E+300", 2, "1E+300")]
    [Arguments("NaN", 2, "NaN")]
    [Arguments("∞", 2, "∞")]
    public async Task Round_Number_ReturnsDigitsOfSettings(string number, int? digitCount, string expectedText)
    {
        await Assert.That(new NumberFormat(digitCount).Round(number)).IsEqualTo(expectedText);
    }

    [Test]
    public async Task Format_DefaultFormat_ReturnsAllDigits()
    {
        await Assert.That(default(NumberFormat).Format(Area)).IsEqualTo("12.4567 m²");
        await Assert.That(NumberFormat.AllDigits).IsEqualTo(default);
    }

    [Test]
    [MethodDataSource(nameof(GetValues))]
    public async Task Format_Value_ReturnsNumbersWithTwoDigits(InspectedValue value, string expectedText)
    {
        await Assert.That(new NumberFormat(2).Format(value)).IsEqualTo(expectedText);
    }

    [Test]
    [Arguments(null, "PlanarFace, 12.4567 m², 12.4567 m², Wall 0.4567")]
    [Arguments(1, "PlanarFace, 12.5 m², 12.5 m², Wall 0.4567")]
    public async Task JoinItems_ItemsWithAndWithoutQuantity_RoundsOnlyQuantities(int? digitCount, string expectedText)
    {
        // Arrange
        var collection = new CollectionValue { ObjectId = "o:1", ItemCount = 3, FirstItems = ["PlanarFace, 12.4567 m²", "12.4567 m²", "Wall 0.4567"], FirstQuantities = [Area, Area, null], Text = "3 items" };

        // Act
        var text = new NumberFormat(digitCount).JoinItems(collection);

        // Assert
        await Assert.That(text).IsEqualTo(expectedText);
    }

    [Test]
    public async Task CompleteText_ObjectWithQuantity_HasAllDigits()
    {
        // Arrange
        var value = new ObjectValue { ObjectId = "o:1", Text = "PlanarFace, 12.5 m²", Quantity = Area with { Text = "12.5 m²" } };

        // Assert
        await Assert.That(value.CompleteText).IsEqualTo("PlanarFace, 12.4567 m²");
    }

    [Test]
    [Arguments("0.52", "0.52")]
    [Arguments("0.4567", "0.46")]
    [Arguments("0.4101", "0.4101")]
    public async Task RoundPrevious_Text_DiffersFromCurrentText(string previousText, string expectedText)
    {
        // Arrange
        var value = new NumberValue { Value = 0.4123, Text = "0.4123" };

        // Act
        var text = new NumberFormat(2).RoundPrevious(value, previousText);

        // Assert
        await Assert.That(text).IsEqualTo(expectedText);
    }

    public static IEnumerable<Func<(InspectedValue Value, string ExpectedText)>> GetValues()
    {
        yield return static () => (new NumberValue { Value = 0.4123, Text = "0.4123" }, "0.41");
        yield return static () => (new QuantityValue { Value = 125.4567, Unit = "mm", InternalValue = 0.4116, Text = "125.4567 mm" }, "125.46 mm");
        yield return static () => (new QuantityValue { Value = 1.5, Unit = "ft", InternalValue = 1.5, Text = "1' 6\"" }, "1' 6\"");
        yield return static () => (new QuantityValue { Value = 12.3828125, Unit = "Feet and fractional inches", InternalValue = 12.3828125, Text = "12' - 4 19/32\"" }, "12' - 4 19/32\"");
        yield return static () => (new QuantityValue { Value = 147.59375, Unit = "\"", InternalValue = 12.2994791666667, Text = "147 19/32\"" }, "147 19/32\"");
        yield return static () => (new QuantityValue { Value = 57.2957795130823, Unit = "°", InternalValue = 1, Text = "57.2957795130823°" }, "57.3°");
        yield return static () => (new QuantityValue { Value = 12.3828125, Unit = "'", InternalValue = 12.3828125, Text = "12.3828125'" }, "12.38'");
        yield return static () => (new VectorValue { X = 0.7071, Y = -0.7071, Z = 0, Text = "0.7071, -0.7071, 0" }, "0.71, -0.71, 0");
        yield return static () => (new QuantityValue { Value = 0.0004, Unit = "m²", InternalValue = 0.0043, Text = "0.0004 m²" }, "0.0004 m²");
        yield return static () => (new VectorValue { X = 1, Y = 6.123233995736766E-17, Z = 0, Text = "1, 6.123233995736766E-17, 0" }, "1, 6.1E-17, 0");
        yield return static () => (new TextValue { Text = "0.4123" }, "0.4123");
        yield return static () => (new ObjectValue { ObjectId = "o:1", Text = "PlanarFace, 12.4567 m²", Quantity = Area }, "PlanarFace, 12.46 m²");
        yield return static () => (new ObjectValue { ObjectId = "o:1", Text = "Line, 12' - 4 19/32\"", Quantity = new QuantityValue { Value = 12.3828125, Unit = "Feet and fractional inches", InternalValue = 12.3828125, Text = "12' - 4 19/32\"" } }, "Line, 12' - 4 19/32\"");
        yield return static () => (new ObjectValue { ObjectId = "o:1", Text = "Pipe, 12.4567 m²" }, "Pipe, 12.4567 m²");
    }
}

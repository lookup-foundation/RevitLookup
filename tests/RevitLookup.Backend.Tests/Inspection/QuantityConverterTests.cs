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
using RevitLookup.Backend.Tests.Inspection.Model;
using TUnit.Assertions.Enums;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Backend.Tests.Inspection;

internal sealed class QuantityConverterTests
{
    private readonly QuantityConverter<SampleDocument> _converter = new(new FakeRevitUnits(), document: null, UnitSystem.Metric);

    [Test]
    public async Task Convert_UnitWithoutSymbol_HasTextOfRevit()
    {
        // Act
        var area = _converter.Convert(0.1, QuantityKind.Area);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(area.Unit).IsEqualTo("Square feet");
            await Assert.That(area.Text).IsEqualTo("about 0.1 square feet");
        }
    }

    [Test]
    [Arguments(1, null)]
    [Arguments(1, FakeRevitUnits.General)]
    [Arguments(double.NaN, QuantityKind.Length)]
    [Arguments(double.PositiveInfinity, QuantityKind.Length)]
    public async Task Convert_NumberWithoutUnit_ReturnsNull(double value, object? specification)
    {
        // Act
        var quantity = _converter.Convert(value, specification);

        // Assert
        await Assert.That(quantity).IsNull();
    }

    [Test]
    public async Task ConvertCoordinates_PointWithInfiniteCoordinate_ReturnsNull()
    {
        // Act
        var coordinates = _converter.ConvertCoordinates(1, 2, double.NegativeInfinity);

        // Assert
        await Assert.That(coordinates).IsNull();
    }

    [Test]
    public async Task ConvertDistance_LongCoordinates_RoundsDigitsOfTheSubtraction()
    {
        // Arrange
        const double start = 1000000.1;
        const double end = 1000000;

        // Act
        var difference = _converter.Convert(start - end, QuantityKind.Length);
        var distances = new[] { _converter.ConvertDistance(start, end), _converter.ConvertDistance(end, start) };

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(difference.Text).IsNotEqualTo("30.48 mm").Because("the subtraction changes the last digits");
            await Assert.That(distances.Select(static distance => distance.Text)).IsEquivalentTo(["30.48 mm", "30.48 mm"], CollectionOrdering.Matching);
        }
    }
}

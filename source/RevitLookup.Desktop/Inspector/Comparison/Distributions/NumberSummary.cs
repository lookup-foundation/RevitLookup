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

using System.Globalization;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Comparison.Distributions;

/// <summary>
///     Represents the numbers of a member.
/// </summary>
internal sealed record NumberSummary
{
    /// <summary>
    ///     Gets the number of the different numbers.
    /// </summary>
    public required int NumberCount { get; init; }

    /// <summary>
    ///     Gets the number of the objects with a number.
    /// </summary>
    public required int ObjectCount { get; init; }

    /// <summary>
    ///     Gets the smallest number.
    /// </summary>
    public required double Minimum { get; init; }

    /// <summary>
    ///     Gets the largest number.
    /// </summary>
    public required double Maximum { get; init; }

    /// <summary>
    ///     Gets the sum of the numbers of all objects.
    /// </summary>
    public required double Sum { get; init; }

    /// <summary>
    ///     Gets the unit of the numbers, or <see langword="null" /> if they have no unit.
    /// </summary>
    public string? Unit { get; init; }

    /// <summary>
    ///     Gets the unit after a number with the space before it, or an empty text.
    /// </summary>
    /// <remarks>Some units have no space, for example a degree.</remarks>
    public required string Suffix { get; init; }

    /// <summary>
    ///     Gets the denominator of the smallest fraction of an inch, or <see langword="null" /> if the texts of the numbers contain no feet and inches.
    /// </summary>
    public int? InchDenominator { get; init; }

    /// <summary>
    ///     Gets the largest number of digits after the point that a number of an object has.
    /// </summary>
    public required int DigitCount { get; init; }

    // The last digit is at most a tenth of a range, because a chart doesn't show a smaller difference
    private int ResultDigitCount => Maximum > Minimum ? Math.Clamp((int)Math.Ceiling(-Math.Log10((Maximum - Minimum) / Distribution.RangeCount)) + 1, 0, DigitCount) : DigitCount;

    /// <summary>
    ///     Gets the average number of an object.
    /// </summary>
    public double Average => Sum / ObjectCount;

    /// <summary>
    ///     Creates a <see cref="NumberSummary" /> from the values of a member.
    /// </summary>
    /// <param name="member">The member with the values of the objects.</param>
    /// <returns>The <see cref="NumberSummary" />, or <see langword="null" /> if the member has no numbers or its numbers have different units.</returns>
    public static NumberSummary? Create(ComparedMember member)
    {
        string? unit = null;
        string? suffix = null;
        int? inchDenominator = null;
        var numberCount = 0;
        var objectCount = 0;
        var minimum = double.PositiveInfinity;
        var maximum = double.NegativeInfinity;
        var sum = 0d;
        var digitCount = 0;

        foreach (var frequency in member.Frequencies)
        {
            if (frequency.Number is not { } number)
            {
                continue;
            }

            if (numberCount > 0 && unit != frequency.Unit)
            {
                return null;
            }

            if (numberCount == 0)
            {
                unit = frequency.Unit;
                suffix = frequency.Member.Value is QuantityValue quantity ? quantity.FindUnit(quantity.Text) : string.Empty;
            }

            if (suffix is null && FeetInchText.FindDenominator(frequency.Text!) is { } denominator)
            {
                inchDenominator = Math.Max(denominator, inchDenominator ?? 1);
            }

            numberCount++;
            objectCount += frequency.ObjectCount;
            minimum = Math.Min(minimum, number);
            maximum = Math.Max(maximum, number);
            sum += number * frequency.ObjectCount;
            digitCount = Math.Max(digitCount, GetDigitCount(number));
        }

        return numberCount == 0 ? null : new NumberSummary { NumberCount = numberCount, ObjectCount = objectCount, Minimum = minimum, Maximum = maximum, Sum = sum, Unit = unit, Suffix = suffix ?? $" {unit}", InchDenominator = inchDenominator, DigitCount = digitCount };
    }

    /// <summary>
    ///     Creates the text of a calculated number with the unit.
    /// </summary>
    /// <param name="number">The sum, the average, or the boundary of a range.</param>
    /// <param name="digitCount">The number of digits after the point, or <see langword="null" /> for the digits that are visible in a chart.</param>
    /// <returns>The text with separators of the thousands.</returns>
    public string FormatResult(double number, int? digitCount)
    {
        if (InchDenominator is { } inchDenominator)
        {
            return FeetInchText.Format(number, inchDenominator);
        }

        var text = NumberText.Format(number, digitCount ?? ResultDigitCount);

        return decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var roundedNumber) ? $"{roundedNumber.ToString("#,0.###############", CultureInfo.InvariantCulture)}{Suffix}" : $"{text}{Suffix}";
    }

    /// <summary>
    ///     Creates the text of a number with the unit.
    /// </summary>
    /// <param name="number">The number.</param>
    /// <param name="digitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The text.</returns>
    public string Format(double number, int? digitCount)
    {
        return InchDenominator is { } inchDenominator ? FeetInchText.Format(number, inchDenominator) : $"{NumberText.Format(number, digitCount)}{Suffix}";
    }

    private static int GetDigitCount(double number)
    {
        // A direct conversion to a decimal number also returns the digits after the precision of a double
        return decimal.TryParse(NumberText.Format(number, digitCount: null), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value.Scale : 0;
    }
}

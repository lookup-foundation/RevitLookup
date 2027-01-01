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
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Comparison.Distributions;

/// <summary>
///     Contains the values of a member as the window shows them.
/// </summary>
internal sealed class Distribution
{
    /// <summary>
    ///     The maximum number of the ranges of a histogram.
    /// </summary>
    public const int RangeCount = 12;

    /// <summary>
    ///     The text of an empty string in the list of one object.
    /// </summary>
    private const string EmptyText = "\"\"";

    /// <summary>
    ///     The part of a range that corrects the error of the division for a number at the start of the range.
    /// </summary>
    private const double RangeTolerance = 1e-6;

    private readonly ComparedMember _member;
    private readonly int? _decimalDigitCount;

    /// <summary>
    ///     Initializes a new instance of the <see cref="Distribution" /> class.
    /// </summary>
    /// <param name="member">The member with the values of the objects.</param>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    public Distribution(ComparedMember member, int? decimalDigitCount)
    {
        _member = member;
        _decimalDigitCount = decimalDigitCount;
        Numbers = NumberSummary.Create(member);
    }

    /// <summary>
    ///     Gets the number of the objects with the member.
    /// </summary>
    public int ObjectCount => _member.ObjectCount;

    /// <summary>
    ///     Gets the number of the different values.
    /// </summary>
    public int ValueCount => _member.Frequencies.Count;

    /// <summary>
    ///     Gets a value indicating whether each of several objects has another value.
    /// </summary>
    public bool IsUnique => ValueCount > 1 && ValueCount == ObjectCount;

    /// <summary>
    ///     Gets the summary of the numbers, or <see langword="null" /> if the member has no numbers with one unit.
    /// </summary>
    public NumberSummary? Numbers { get; }

    /// <summary>
    ///     Gets a value indicating whether ranges show the numbers better than separate values.
    /// </summary>
    public bool HasRanges => Numbers is { NumberCount: >= RangeCount };

    /// <summary>
    ///     Gets the text with the number of the different values.
    /// </summary>
    public string CountText => FormatCount(ValueCount, IsUnique ? "unique values" : "values");

    /// <summary>
    ///     Finds the values that most objects have.
    /// </summary>
    /// <param name="maxCount">The maximum number of the values.</param>
    /// <param name="getWeight">The function that returns the weight of a value by its index, or <see langword="null" /> for the number of the objects.</param>
    /// <returns>The values and the group with the other ones.</returns>
    /// <remarks>
    ///     Numbers that look the same after the rounding are one value.
    ///     The group contains several values, because one more value takes the same place as the group.
    ///     Without weights, the group also contains each value of a single object, because the order of these values has no meaning.
    /// </remarks>
    public FrequentValues GetFrequentValues(int maxCount, Func<int, double>? getWeight = null)
    {
        var groups = GroupEqualTexts();
        var frequentGroups = groups.OrderByDescending(group => GetSum(group.ValueIndexes, getWeight));

        if (groups.Length - 1 <= maxCount)
        {
            return new FrequentValues { Values = [..frequentGroups.Select(group => CreateGroup(group.Text, group.ValueIndexes))] };
        }

        ValueGroup[] values = [..frequentGroups.Take(maxCount).Select(group => CreateGroup(group.Text, group.ValueIndexes)).Where(group => getWeight is not null || group.ObjectCount > 1)];
        var firstIndexes = values.Select(group => group.ValueIndexes[0]).ToHashSet();
        var otherIndexes = new List<int>(ValueCount);
        foreach (var group in groups)
        {
            if (!firstIndexes.Contains(group.ValueIndexes[0]))
            {
                otherIndexes.AddRange(group.ValueIndexes.AsSpan());
            }
        }

        var otherCount = groups.Length - values.Length;
        var rest = CreateGroup(string.Empty, otherIndexes);

        return new FrequentValues { Values = values, Rest = rest with { Text = FormatCount(otherCount, rest.ObjectCount == otherCount ? "unique values" : "other values") } };
    }

    /// <summary>
    ///     Divides the numbers into ranges of the same size.
    /// </summary>
    /// <returns>The ranges from the smallest number to the largest one. A range without a number has no objects.</returns>
    /// <remarks>The size of a range is a multiple of the smallest difference between two numbers. Lengths with a step of 100 mm have the same number of possible values in each range.</remarks>
    public IReadOnlyList<ValueGroup> GetRanges()
    {
        var numbers = Numbers!;
        var step = GetSmallestDifference();
        var stepCount = Math.Round((numbers.Maximum - numbers.Minimum) / step) + 1;
        var size = Math.Ceiling(stepCount / RangeCount) * step;
        var ranges = _member.Frequencies.Index().Where(item => item.Item.Number is not null).ToLookup(item => Math.Min((int)((item.Item.Number!.Value - numbers.Minimum) / size + RangeTolerance), RangeCount - 1));

        return [..Enumerable.Range(0, ranges.Max(range => range.Key) + 1).Select(index => CreateGroup($"{numbers.FormatResult(numbers.Minimum + index * size, _decimalDigitCount)} – {numbers.FormatResult(numbers.Minimum + (index + 1) * size, _decimalDigitCount)}", [..ranges[index].Select(item => item.Index)]))];
    }

    /// <summary>
    ///     Creates the text of a value.
    /// </summary>
    /// <param name="frequency">The value.</param>
    /// <returns>The text that the list of one object also shows.</returns>
    public string FormatValue(ValueFrequency frequency)
    {
        var text = ValueFormatter.FormatText(frequency.Member, _decimalDigitCount);

        return text.Length == 0 ? EmptyText : text;
    }

    private double GetSmallestDifference()
    {
        var numbers = _member.Frequencies.Select(frequency => frequency.Number).OfType<double>().Distinct().Order().ToArray();

        return numbers.Zip(numbers.Skip(1), (number, nextNumber) => nextNumber - number).Min();
    }

    private (string? Text, ArraySegment<int> ValueIndexes)[] GroupEqualTexts()
    {
        if (_decimalDigitCount is null && Numbers?.InchDenominator is null || !_member.Frequencies.Any(frequency => frequency.HasDigits))
        {
            int[] indexes = [..Enumerable.Range(0, ValueCount)];

            return [..indexes.Select(index => ((string?)null, new ArraySegment<int>(indexes, index, count: 1)))];
        }

        return [.._member.Frequencies.Index().GroupBy(frequency => FormatValue(frequency.Item), frequency => frequency.Index).Select(group => ((string?)group.Key, new ArraySegment<int>(group.ToArray())))];
    }

    private double GetSum(ArraySegment<int> valueIndexes, Func<int, double>? getWeight)
    {
        var sum = 0d;
        foreach (var index in valueIndexes)
        {
            sum += getWeight?.Invoke(index) ?? _member.Frequencies[index].ObjectCount;
        }

        return sum;
    }

    private ValueGroup CreateGroup(string? text, IReadOnlyList<int> valueIndexes)
    {
        return new ValueGroup { Text = text ?? FormatValue(_member.Frequencies[valueIndexes[0]]), ObjectCount = valueIndexes.Sum(index => _member.Frequencies[index].ObjectCount), ValueIndexes = valueIndexes };
    }

    private static string FormatCount(int count, string name)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{count:N0} {name}");
    }
}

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

using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Comparison.Shares;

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
    public int ValueCount => _member.Shares.Count;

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
    ///     Finds the values that most objects have.
    /// </summary>
    /// <param name="maxCount">The maximum number of the values.</param>
    /// <param name="getWeight">The function that returns the weight of a value by its index, or <see langword="null" /> for the number of the objects.</param>
    /// <returns>The values from the most frequent one to the rarest one, or from the largest weight to the smallest one.</returns>
    /// <remarks>Numbers that look the same after the rounding are one value.</remarks>
    public IReadOnlyList<ValueGroup> GetFrequentValues(int maxCount, Func<int, double>? getWeight = null)
    {
        getWeight ??= index => _member.Shares[index].ObjectCount;
        var shares = _member.Shares.Index();

        // Only a rounding results in equal texts, and Revit rounds the fractions of an inch
        var groups = _decimalDigitCount is null && Numbers?.InchDenominator is null || !_member.Shares.Any(share => share.HasDigits)
            ? shares.OrderByDescending(item => getWeight(item.Index)).Take(maxCount).Select(item => CreateGroup(FormatShare(item.Item), [item]))
            : shares.GroupBy(item => FormatShare(item.Item)).Select(group => CreateGroup(group.Key, [..group])).OrderByDescending(group => group.ShareIndexes.Sum(getWeight)).Take(maxCount);

        return groups.ToArray();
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
        var ranges = _member.Shares.Index().Where(item => item.Item.Number is not null).ToLookup(item => Math.Min((int)((item.Item.Number!.Value - numbers.Minimum) / size + RangeTolerance), RangeCount - 1));

        return [..Enumerable.Range(0, ranges.Max(range => range.Key) + 1).Select(index => CreateGroup($"{numbers.FormatResult(numbers.Minimum + index * size, _decimalDigitCount)} – {numbers.FormatResult(numbers.Minimum + (index + 1) * size, _decimalDigitCount)}", [..ranges[index]]))];
    }

    /// <summary>
    ///     Creates the text of a value.
    /// </summary>
    /// <param name="share">The value.</param>
    /// <returns>The text that the list of one object also shows.</returns>
    public string FormatShare(ValueShare share)
    {
        var text = ValueFormatter.FormatText(share.Member, _decimalDigitCount);

        return text.Length == 0 ? EmptyText : text;
    }

    private double GetSmallestDifference()
    {
        var numbers = _member.Shares.Select(share => share.Number).OfType<double>().Distinct().Order().ToArray();

        return numbers.Zip(numbers.Skip(1), (number, nextNumber) => nextNumber - number).Min();
    }

    private static ValueGroup CreateGroup(string text, IReadOnlyList<(int Index, ValueShare Item)> shares)
    {
        return new ValueGroup { Text = text, ObjectCount = shares.Sum(item => item.Item.ObjectCount), ShareIndexes = [..shares.Select(item => item.Index)] };
    }
}

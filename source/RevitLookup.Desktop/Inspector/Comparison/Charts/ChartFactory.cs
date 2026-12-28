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
using RevitLookup.Desktop.Inspector.Comparison.Shares;

namespace RevitLookup.Desktop.Inspector.Comparison.Charts;

/// <summary>
///     Creates the chart of the values of a member.
/// </summary>
/// <remarks>Only the values determine the form of the chart, therefore a member of any type has the same rule.</remarks>
internal static class ChartFactory
{
    /// <summary>
    ///     The largest difference between two coordinates that Revit considers equal.
    /// </summary>
    private const double Tolerance = 1.0e-9;

    /// <summary>
    ///     The points of the compass clockwise from the Y axis.
    /// </summary>
    private static readonly string[] Directions = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    /// <summary>
    ///     Determines whether a chart of a member shows more than a list of its values.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the objects form groups; <see langword="false" /> if most of them have a separate value.</returns>
    public static bool HasGroups(ComparedRow member)
    {
        var distribution = member.Distribution;

        return distribution.HasRanges || distribution.ObjectCount > Directions.Length && IsDirection(member.Values) || !distribution.IsUnique && (distribution.ValueCount <= ComparedRow.VisibleShareCount || distribution.ValueCount <= distribution.ObjectCount / 2);
    }

    /// <summary>
    ///     Determines whether each value is a horizontal direction.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the values are horizontal vectors with a length of 1; otherwise, <see langword="false" />.</returns>
    public static bool IsDirection(ComparedMember member)
    {
        return member.Shares.All(share => share.Member.Value is VectorValue vector && Math.Abs(vector.Z) <= Tolerance && Math.Abs(vector.X * vector.X + vector.Y * vector.Y - 1) <= Tolerance);
    }

    /// <summary>
    ///     Creates the chart of a card.
    /// </summary>
    /// <param name="step">The step with the set.</param>
    /// <param name="member">The member.</param>
    /// <param name="measure">The meaning of the length of a bar.</param>
    /// <param name="barCount">The number of the bars. Columns ignore it.</param>
    /// <returns>The chart.</returns>
    public static ChartContent Create(ComparisonStep step, ComparedRow member, ChartMeasure measure, int barCount)
    {
        if (member.Distribution.HasRanges)
        {
            var numbers = member.Distribution.Numbers!;

            return CreateColumns(step, member, member.Distribution.GetRanges(), measure) with { StartText = numbers.FormatResult(numbers.Minimum, step.DecimalDigitCount), EndText = numbers.FormatResult(numbers.Maximum, step.DecimalDigitCount) };
        }

        return IsDirection(member.Values) ? CreateColumns(step, member, GetDirections(member.Values), measure) with { HasColumnNames = true } : CreateBars(step, member, measure, barCount);
    }

    /// <summary>
    ///     Creates the small chart in the header of a table.
    /// </summary>
    /// <param name="step">The step with the set.</param>
    /// <param name="member">The member.</param>
    /// <returns>The chart, or <see langword="null" /> if the objects don't form groups.</returns>
    public static ChartContent? CreateHeader(ComparisonStep step, ComparedRow member)
    {
        if (!member.Values.IsDifferent || !HasGroups(member))
        {
            return null;
        }

        return CreateColumns(step, member, member.Distribution.HasRanges ? member.Distribution.GetRanges() : member.Distribution.GetFrequentValues(Distribution.RangeCount), ChartMeasure.ObjectCount);
    }

    /// <summary>
    ///     Gets the number of the visible bars.
    /// </summary>
    /// <param name="count">The number of all bars.</param>
    /// <param name="barCount">The maximum number.</param>
    /// <returns>The number. The text about one more bar has the height of this bar, therefore the chart shows the bar.</returns>
    public static int GetBarCount(int count, int barCount)
    {
        return count == barCount + 1 ? count : Math.Min(count, barCount);
    }

    /// <summary>
    ///     Creates the text about the bars that the chart doesn't show.
    /// </summary>
    /// <param name="count">The number of all bars.</param>
    /// <param name="barCount">The maximum number of the visible bars.</param>
    /// <param name="name">The name of the bars in the plural form.</param>
    /// <returns>The text, or <see langword="null" /> if the chart shows all bars.</returns>
    public static string? GetRestText(int count, int barCount, string name)
    {
        return count > GetBarCount(count, barCount) ? string.Create(CultureInfo.InvariantCulture, $"And {count - GetBarCount(count, barCount):N0} {name}") : null;
    }

    private static ChartContent CreateColumns(ComparisonStep step, ComparedRow member, IReadOnlyList<ValueGroup> groups, ChartMeasure measure)
    {
        var sums = measure.GetSums(member.Values, step.Comparison);

        return new ChartContent
        {
            Bars = [..groups.Select(group => CreateBar(step, member, group, sums))],
            HasColumns = true,
            Format = sum => measure.Format(sum, step.DecimalDigitCount)
        };
    }

    private static ChartContent CreateBars(ComparisonStep step, ComparedRow member, ChartMeasure measure, int barCount)
    {
        var sums = measure.GetSums(member.Values, step.Comparison);
        var values = member.Distribution.GetFrequentValues(GetBarCount(member.Distribution.ValueCount, barCount), index => sums[index]);

        return new ChartContent
        {
            Bars = [..values.Select(group => CreateBar(step, member, group, sums))],
            Maximum = sums.Sum(),
            Format = sum => measure.Format(sum, step.DecimalDigitCount)
        };
    }

    private static ChartBar CreateBar(ComparisonStep step, ComparedRow member, ValueGroup group, double[] sums)
    {
        return new ChartBar { Name = group.Text, Value = group.ShareIndexes.Sum(index => sums[index]), Open = isNewWindow => step.Filter(member, group, isNewWindow) };
    }

    private static ValueGroup[] GetDirections(ComparedMember member)
    {
        var shares = member.Shares.Index().ToLookup(share => GetDirection((VectorValue)share.Item.Member.Value!));

        return [..Directions.Select((name, index) => new ValueGroup { Text = name, ObjectCount = shares[index].Sum(share => share.Item.ObjectCount), ShareIndexes = [..shares[index].Select(share => share.Index)] })];
    }

    private static int GetDirection(VectorValue vector)
    {
        var turn = Math.Atan2(vector.X, vector.Y) / (2 * Math.PI);

        return ((int)Math.Round(turn * Directions.Length) + Directions.Length) % Directions.Length;
    }
}

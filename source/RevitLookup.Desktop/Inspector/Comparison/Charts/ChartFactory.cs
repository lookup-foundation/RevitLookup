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
using RevitLookup.Desktop.Inspector.Comparison.Distributions;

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
    public static bool HasGroups(ComparedMemberRow member)
    {
        var distribution = member.Distribution;

        return distribution.HasRanges || distribution.ObjectCount > Directions.Length && IsDirection(member.Values) || !distribution.IsUnique && (distribution.ValueCount <= ComparedMemberRow.VisibleValueCount || distribution.ValueCount <= distribution.ObjectCount / 2);
    }

    /// <summary>
    ///     Determines whether each value is a horizontal direction.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the values are horizontal vectors with a length of 1; otherwise, <see langword="false" />.</returns>
    public static bool IsDirection(ComparedMember member)
    {
        return member.Frequencies.All(frequency => frequency.Member.Value is VectorValue vector && Math.Abs(vector.Z) <= Tolerance && Math.Abs(vector.X * vector.X + vector.Y * vector.Y - 1) <= Tolerance);
    }

    /// <summary>
    ///     Creates the chart of a card.
    /// </summary>
    /// <param name="step">The step with the set.</param>
    /// <param name="member">The member.</param>
    /// <param name="measure">The meaning of the length of a bar.</param>
    /// <param name="barCount">The number of the bars. Columns ignore it.</param>
    /// <returns>The chart.</returns>
    public static ChartContent Create(ComparisonStep step, ComparedMemberRow member, ChartMeasure measure, int barCount)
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
    /// <returns>The chart, or <see langword="null" /> if the most frequent values describe less than half of the objects.</returns>
    public static ChartContent? CreateHeader(ComparisonStep step, ComparedMemberRow member)
    {
        if (!member.Values.IsDifferent || !HasGroups(member))
        {
            return null;
        }

        if (member.Distribution.HasRanges)
        {
            return CreateColumns(step, member, member.Distribution.GetRanges(), ChartMeasure.ObjectCount);
        }

        var frequentValues = member.Distribution.GetFrequentValues(Distribution.RangeCount);

        return frequentValues.HasMostObjects ? CreateColumns(step, member, frequentValues.All, ChartMeasure.ObjectCount) : null;
    }

    private static ChartContent CreateColumns(ComparisonStep step, ComparedMemberRow member, IReadOnlyList<ValueGroup> groups, ChartMeasure measure)
    {
        var sums = measure.GetSums(member.Values, step.Comparison);

        return new ChartContent
        {
            Bars = [..groups.Select(group => CreateBar(step, member, group, sums))],
            HasColumns = true,
            Format = measure.CreateFormat(step.DecimalDigitCount)
        };
    }

    private static ChartContent CreateBars(ComparisonStep step, ComparedMemberRow member, ChartMeasure measure, int barCount)
    {
        var sums = measure.GetSums(member.Values, step.Comparison);
        var values = member.Distribution.GetFrequentValues(barCount, measure.Member is null ? null : index => sums[index]);

        return new ChartContent
        {
            Bars = [..values.All.Select(group => CreateBar(step, member, group, sums))],
            Maximum = sums.Sum(),
            Format = measure.CreateFormat(step.DecimalDigitCount)
        };
    }

    private static ChartBar CreateBar(ComparisonStep step, ComparedMemberRow member, ValueGroup group, double[] sums)
    {
        return new ChartBar { Name = group.Text, Value = group.ValueIndexes.Sum(index => sums[index]), Open = step.Navigator.CreateFilter(member, group) };
    }

    private static ValueGroup[] GetDirections(ComparedMember member)
    {
        var frequencies = member.Frequencies.Index().ToLookup(frequency => GetDirection((VectorValue)frequency.Item.Member.Value!));

        return [..Directions.Select((name, index) => new ValueGroup { Text = name, ObjectCount = frequencies[index].Sum(frequency => frequency.Item.ObjectCount), ValueIndexes = [..frequencies[index].Select(frequency => frequency.Index)] })];
    }

    private static int GetDirection(VectorValue vector)
    {
        var turn = Math.Atan2(vector.X, vector.Y) / (2 * Math.PI);

        return ((int)Math.Round(turn * Directions.Length) + Directions.Length) % Directions.Length;
    }
}

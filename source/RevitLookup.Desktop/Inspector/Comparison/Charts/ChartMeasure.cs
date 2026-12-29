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
using RevitLookup.Desktop.Inspector.Comparison.Shares;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Comparison.Charts;

/// <summary>
///     Represents the meaning of the length of a bar: the number of the objects or the sum of one of their quantities.
/// </summary>
/// <param name="Member">The member with the quantity, or <see langword="null" /> for the number of the objects.</param>
internal sealed record ChartMeasure(ComparedMember? Member)
{
    /// <summary>
    ///     Gets the number of the objects.
    /// </summary>
    public static ChartMeasure ObjectCount { get; } = new((ComparedMember?)null);

    /// <summary>
    ///     Gets the name in the list of the measures.
    /// </summary>
    public string Name => Member?.Declaration.Name ?? "Number of objects";

    /// <summary>
    ///     Determines whether the sum of the values of a member has a meaning.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the member has quantities with one unit; otherwise, <see langword="false" />.</returns>
    /// <remarks>A negative number has no length, and the objects without a value don't change the sum.</remarks>
    public static bool IsQuantity(ComparedMember member)
    {
        return NumberSummary.Create(member) is { Unit.Length: > 0, Minimum: >= 0, Maximum: > 0 };
    }

    /// <summary>
    ///     Adds the numbers of the objects with each value of a member.
    /// </summary>
    /// <param name="member">The member that divides the objects.</param>
    /// <param name="comparison">The values of the objects.</param>
    /// <returns>The sums in the order of <see cref="ComparedMember.Shares" />.</returns>
    public double[] GetSums(ComparedMember member, ObjectComparison comparison)
    {
        if (Member is null)
        {
            return [..member.Shares.Select(share => (double)share.ObjectCount)];
        }

        var sums = new double[member.Shares.Count];
        for (var index = 0; index < comparison.ObjectCount; index++)
        {
            if (comparison.IsRead(index))
            {
                sums[member.GetShareIndex(index)] += Member.Shares[Member.GetShareIndex(index)].Number ?? 0;
            }
        }

        return sums;
    }

    /// <summary>
    ///     Creates the function that formats the sums of a chart.
    /// </summary>
    /// <param name="decimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
    /// <returns>The function that returns the text of a sum with the unit.</returns>
    public Func<double, string> CreateFormat(int? decimalDigitCount)
    {
        if (Member is null)
        {
            return static count => count.ToString("N0", CultureInfo.InvariantCulture);
        }

        var numbers = NumberSummary.Create(Member)!;

        return sum => numbers.FormatResult(sum, decimalDigitCount);
    }
}

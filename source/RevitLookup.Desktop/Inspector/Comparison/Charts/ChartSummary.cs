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

namespace RevitLookup.Desktop.Inspector.Comparison.Charts;

/// <summary>
///     Represents the chart of a card with the texts around it.
/// </summary>
/// <param name="createContent">The function that creates the chart. Only a visible card calls it.</param>
internal sealed class ChartSummary(Func<ChartContent> createContent)
{
    /// <summary>
    ///     Gets the text with the number of the different values, of the branches, or of the parameters.
    /// </summary>
    public required string CountText { get; init; }

    /// <summary>
    ///     Gets the chart.
    /// </summary>
    public ChartContent Content => field ??= createContent();

    /// <summary>
    ///     Gets the text about the parameters without a bar, or <see langword="null" />.
    /// </summary>
    public string? RestText { get; init; }

    /// <summary>
    ///     Gets the text of the average number, or <see langword="null" /> if the values aren't numbers.
    /// </summary>
    public string? Average { get; init; }

    /// <summary>
    ///     Gets the text of the sum, or <see langword="null" /> if the values aren't numbers.
    /// </summary>
    public string? Sum { get; init; }

    /// <summary>
    ///     Gets the text with the names of the other members that divide the objects into the same groups, or <see langword="null" />.
    /// </summary>
    public string? SameMembers { get; init; }
}

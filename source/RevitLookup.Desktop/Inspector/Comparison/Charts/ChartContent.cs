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
///     Represents the data of a chart.
/// </summary>
internal sealed record ChartContent
{
    /// <summary>
    ///     Gets the columns or the bars.
    /// </summary>
    public required IReadOnlyList<ChartBar> Bars { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the chart consists of vertical columns.
    /// </summary>
    /// <remarks>Ranges and directions have an order, and columns show it. Other values are bars with their names.</remarks>
    public bool HasColumns { get; init; }

    /// <summary>
    ///     Gets a value indicating whether each column has its name.
    /// </summary>
    public bool HasColumnNames { get; init; }

    /// <summary>
    ///     Gets the number that a bar with the full length shows, or <see langword="null" /> for the largest number of the bars.
    /// </summary>
    public double? Maximum { get; init; }

    /// <summary>
    ///     Gets the text under the first column, or <see langword="null" />.
    /// </summary>
    public string? StartText { get; init; }

    /// <summary>
    ///     Gets the text under the last column, or <see langword="null" />.
    /// </summary>
    public string? EndText { get; init; }

    /// <summary>
    ///     Gets the function that creates the text of a number.
    /// </summary>
    public required Func<double, string> Format { get; init; }
}

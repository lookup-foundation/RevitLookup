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
///     Represents a column or a bar of a chart.
/// </summary>
internal sealed record ChartBar
{
    /// <summary>
    ///     Gets the name of the value, of the range, or of the branch.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets the number that the length shows.
    /// </summary>
    public required double Value { get; init; }

    /// <summary>
    ///     Gets the function that opens the objects of the bar, or <see langword="null" /> if the bar contains the complete set. The argument is <see langword="true" /> for a new window.
    /// </summary>
    public required Action<bool>? Open { get; init; }
}

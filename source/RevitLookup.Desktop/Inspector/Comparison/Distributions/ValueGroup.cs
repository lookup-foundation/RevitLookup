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

namespace RevitLookup.Desktop.Inspector.Comparison.Distributions;

/// <summary>
///     Represents the values of a member that the window shows together: equal texts, or the numbers of one range.
/// </summary>
internal sealed record ValueGroup
{
    /// <summary>
    ///     Gets the text of the value or of the range.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    ///     Gets the number of the objects with these values.
    /// </summary>
    public required int ObjectCount { get; init; }

    /// <summary>
    ///     Gets the indexes of the values in <see cref="ComparedMember.Frequencies" />.
    /// </summary>
    public required IReadOnlyList<int> ValueIndexes { get; init; }
}

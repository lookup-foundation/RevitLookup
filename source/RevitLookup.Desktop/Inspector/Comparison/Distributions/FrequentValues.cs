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
///     Represents the most frequent values of a member and one group with all other ones.
/// </summary>
internal sealed record FrequentValues
{
    /// <summary>
    ///     Gets the values from the most frequent one to the rarest one, or from the largest weight to the smallest one.
    /// </summary>
    public required IReadOnlyList<ValueGroup> Values { get; init; }

    /// <summary>
    ///     Gets the group with the other values, or <see langword="null" /> if <see cref="Values" /> contains all of them.
    /// </summary>
    public ValueGroup? Rest { get; init; }

    /// <summary>
    ///     Gets <see cref="Values" /> followed by <see cref="Rest" />.
    /// </summary>
    public IReadOnlyList<ValueGroup> All => Rest is null ? Values : [..Values, Rest];

    /// <summary>
    ///     Gets a value indicating whether <see cref="Values" /> describe at least half of the objects.
    /// </summary>
    public bool DescribeMostObjects => Rest is null || Values.Sum(static values => values.ObjectCount) >= Rest.ObjectCount;
}

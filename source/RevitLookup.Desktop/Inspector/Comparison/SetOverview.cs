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

using CommunityToolkit.Mvvm.Input;
using RevitLookup.Desktop.Inspector.Comparison.Charts;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Represents the description of a set in the pane at the right of the members.
/// </summary>
internal sealed record SetOverview
{
    /// <summary>
    ///     The maximum number of <see cref="Charts" />.
    /// </summary>
    public const int ChartCount = 4;

    /// <summary>
    ///     Gets the name of the set.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets the declaration of the member whose values the set compares, or <see langword="null" />.
    /// </summary>
    public string? Signature { get; init; }

    /// <summary>
    ///     Gets the class of all objects, or <see langword="null" /> if they have different classes.
    /// </summary>
    public string? Type { get; init; }

    /// <summary>
    ///     Gets the documentation of <see cref="Type" />, or <see langword="null" />.
    /// </summary>
    public string? Summary { get; init; }

    /// <summary>
    ///     Gets the first charts, or an empty list if the window already shows all charts.
    /// </summary>
    public IReadOnlyList<ChartCard> Charts { get; init; } = [];

    /// <summary>
    ///     Gets the text with the number of the members whose value is the same for all objects, or an empty text if the set has none.
    /// </summary>
    public string CommonMembers { get; init; } = string.Empty;

    /// <summary>
    ///     Gets the names of the members whose value is different for each object.
    /// </summary>
    public IReadOnlyList<string> UniqueMembers { get; init; } = [];

    /// <summary>
    ///     Gets the command that shows the charts in place of the list, or <see langword="null" /> if the window already shows them or the set has none.
    /// </summary>
    public IRelayCommand? ShowChartsCommand { get; init; }
}

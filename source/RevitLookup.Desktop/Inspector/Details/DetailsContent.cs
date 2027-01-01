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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Details.Pictures;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Represents the texts and the picture of the pane.
/// </summary>
internal sealed record DetailsContent
{
    /// <summary>
    ///     Gets the name of the object or the member.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    ///     Gets the full name of the type or the declaration of the member.
    /// </summary>
    public string Subtitle { get; init; } = string.Empty;

    /// <summary>
    ///     Gets the explanation of a rule, an updater, a service, or a schema, or <see langword="null" />.
    /// </summary>
    public string? Summary { get; init; }

    /// <summary>
    ///     Gets the reason why the member has no value, or <see langword="null" />.
    /// </summary>
    public string? Explanation { get; init; }

    /// <summary>
    ///     Gets the picture, or <see langword="null" />.
    /// </summary>
    public Picture? Picture { get; init; }

    /// <summary>
    ///     Gets the identifier of the object with the <see cref="Actions" />, or <see langword="null" />.
    /// </summary>
    public string? ObjectId { get; init; }

    /// <summary>
    ///     Gets the commands of the object that have no keys.
    /// </summary>
    public IReadOnlyList<ObjectAction> Actions { get; init; } = [];

    /// <summary>
    ///     Gets the named values that describe the object or the member.
    /// </summary>
    public IReadOnlyList<NamedValue> Values { get; init; } = [];

    /// <summary>
    ///     Gets the number as a length, an area, a volume, and an angle, or the coordinates of a point as lengths, in the selected units.
    /// </summary>
    public IReadOnlyList<NamedValue> Conversions { get; init; } = [];

    /// <summary>
    ///     Gets the time and the memory of the evaluation.
    /// </summary>
    public IReadOnlyList<NamedValue> Performance { get; init; } = [];

    /// <summary>
    ///     Gets the charts of a set.
    /// </summary>
    public IReadOnlyList<ChartCard> Charts { get; init; } = [];

    /// <summary>
    ///     Gets the command that shows all charts of a set, or <see langword="null" />.
    /// </summary>
    public IRelayCommand? ShowChartsCommand { get; init; }
}

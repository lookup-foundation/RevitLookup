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

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Rows;

namespace RevitLookup.Desktop.Inspector.Comparison.Charts;

/// <summary>
///     Represents a card with one chart.
/// </summary>
/// <param name="step">The step with the set.</param>
/// <param name="name">The name of the member or of the summary.</param>
/// <param name="member">The member, or <see langword="null" /> if the card compares branches or parameters.</param>
/// <param name="summary">The chart with its texts.</param>
internal sealed partial class ChartCard(ComparisonStep step, string name, ComparedMemberRow? member, ChartSummary summary) : InspectorRow
{
    /// <inheritdoc />
    public override string Name { get; } = name;

    /// <summary>
    ///     Gets the member, or <see langword="null" /> if the card compares branches or parameters.
    /// </summary>
    public ComparedMemberRow? Member { get; } = member;

    /// <summary>
    ///     Gets the chart with its texts.
    /// </summary>
    [ObservableProperty]
    public partial ChartSummary Summary { get; set; } = summary;

    /// <inheritdoc />
    protected override IEnumerable<string?> ValueTexts => Summary.Content is { HasColumns: true, HasColumnNames: false } ranges ? [ranges.StartText, ranges.EndText] : Summary.Content.Bars.Select(static string? (bar) => bar.Name);

    /// <inheritdoc />
    protected override IEnumerable<string?> HiddenTexts => [Member?.Declaration.Identifier];

    [RelayCommand]
    private void Select()
    {
        step.SelectedRow = Member;
    }
}

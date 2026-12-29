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
using RevitLookup.Desktop.Inspector.Comparison.Shares;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Represents a member of several objects.
/// </summary>
/// <remarks>The list shows it as a row, the table as a column, and the charts as a card.</remarks>
internal sealed partial class ComparedRow : DeclaredRow
{
    /// <summary>
    ///     The maximum number of the most frequent values that a row shows.
    /// </summary>
    public const int VisibleShareCount = 4;

    private readonly ComparisonStep _step;
    private Distribution? _distribution;
    private FrequentValues? _frequentValues;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ComparedRow" /> class.
    /// </summary>
    /// <param name="step">The step with the set.</param>
    /// <param name="values">The values of the objects.</param>
    public ComparedRow(ComparisonStep step, ComparedMember values) : base(values.Declaration)
    {
        _step = step;
        Values = values;
    }

    /// <inheritdoc />
    /// <remarks>A set has no other place for the parameters of its objects.</remarks>
    public override bool IsInAllMembers => true;

    /// <summary>
    ///     Gets the values of the objects.
    /// </summary>
    public ComparedMember Values { get; private set; }

    /// <summary>
    ///     Gets the values as the window shows them.
    /// </summary>
    public Distribution Distribution => _distribution ??= new Distribution(Values, _step.DecimalDigitCount);

    /// <summary>
    ///     Gets the value of all objects, or <see langword="null" /> if they have different values.
    /// </summary>
    public MemberContent? CommonValue => Values.IsDifferent ? null : new MemberContent(Values.Shares[0].Member, OpenCommand, _step.DecimalDigitCount);

    /// <summary>
    ///     Gets a value indicating whether each object has another value.
    /// </summary>
    /// <remarks>The property returns <see langword="false" /> for a few objects, because a person compares them by their values.</remarks>
    public bool HasOnlyUniqueValues => Distribution.IsUnique && Distribution.ValueCount > VisibleShareCount;

    /// <summary>
    ///     Gets the most frequent values and the group with the other ones, or an empty list if the most frequent values describe less than half of the objects.
    /// </summary>
    public IReadOnlyList<ShareSegment> Shares => HasShares ? CreateShares() : [];

    /// <summary>
    ///     Gets the smallest and the largest number, or <see langword="null" /> if the row shows <see cref="Shares" /> or the values aren't numbers.
    /// </summary>
    public string? Range => Values.IsDifferent && !HasShares && Distribution.Numbers is { NumberCount: > 1 } numbers ? $"{numbers.FormatResult(numbers.Minimum, _step.DecimalDigitCount)} – {numbers.FormatResult(numbers.Maximum, _step.DecimalDigitCount)}" : null;

    /// <summary>
    ///     Gets the text with the number of the different values, or an empty text if the row shows <see cref="Shares" />.
    /// </summary>
    public string Summary => Values.IsDifferent && !HasShares ? Distribution.CountText : string.Empty;

    /// <summary>
    ///     Gets the chart of the values, or <see langword="null" /> if the objects have one value or most of them have a separate value.
    /// </summary>
    public ChartContent? Chart => Values.IsDifferent && ChartFactory.HasGroups(this) ? ChartFactory.Create(_step, this, ChartMeasure.ObjectCount, VisibleShareCount) : null;

    /// <summary>
    ///     Gets the chart in the header of the table, or <see langword="null" /> if the most frequent values describe less than half of the objects.
    /// </summary>
    public ChartContent? HeaderChart => ChartFactory.CreateHeader(_step, this);

    /// <summary>
    ///     Gets the text in place of <see cref="HeaderChart" />, or <see langword="null" /> if the header has a chart or the objects have a few values.
    /// </summary>
    public string? HeaderText => Distribution.ValueCount > VisibleShareCount && HeaderChart is null ? Distribution.CountText : null;

    /// <summary>
    ///     Gets or sets a value indicating whether the table has a column for the member.
    /// </summary>
    public bool IsColumn
    {
        get => _step.Table.IsColumn(this);
        set => _step.Table.ChooseColumn(this, value);
    }

    /// <summary>
    ///     Gets a value indicating whether all objects have the same value, which opens as an object or a collection.
    /// </summary>
    public bool CanOpen => !Values.IsDifferent && Values.Shares[0].CanOpen;

    private FrequentValues FrequentValues => _frequentValues ??= Distribution.GetFrequentValues(VisibleShareCount);

    private bool HasShares => Values.IsDifferent && !HasOnlyUniqueValues && FrequentValues.DescribeMostObjects;

    /// <summary>
    ///     Shows the values after a reading.
    /// </summary>
    /// <param name="values">The values of the objects.</param>
    public void Show(ComparedMember values)
    {
        Values = values;
        Update();
    }

    /// <summary>
    ///     Shows the values again after a change of their number or of the settings.
    /// </summary>
    public void Update()
    {
        _distribution = null;
        _frequentValues = null;
        OnPropertyChanged(nameof(Values));
        OnPropertyChanged(nameof(Distribution));
        OnPropertyChanged(nameof(CommonValue));
        OnPropertyChanged(nameof(Shares));
        OnPropertyChanged(nameof(Range));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(HeaderChart));
        OnPropertyChanged(nameof(HeaderText));
        OnPropertyChanged(nameof(CanOpen));
        OpenCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    ///     Updates <see cref="IsColumn" /> after a change of the columns.
    /// </summary>
    public void UpdateColumn()
    {
        OnPropertyChanged(nameof(IsColumn));
    }

    /// <summary>
    ///     Opens the common value in a new window.
    /// </summary>
    public void OpenInNewWindow()
    {
        _step.OpenCommonValue(this, isNewWindow: true);
    }

    /// <summary>
    ///     Opens the objects with some of the values.
    /// </summary>
    /// <param name="values">The values.</param>
    [RelayCommand]
    public void Filter(ValueGroup values)
    {
        _step.Filter(this, values, isNewWindow: false);
    }

    /// <summary>
    ///     Opens the objects with some of the values in a new window.
    /// </summary>
    /// <param name="values">The values.</param>
    public void FilterInNewWindow(ValueGroup values)
    {
        _step.Filter(this, values, isNewWindow: true);
    }

    /// <inheritdoc />
    protected override void TogglePin()
    {
        _step.TogglePin(this);
    }

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Open()
    {
        _step.OpenCommonValue(this, isNewWindow: false);
    }

    private ShareSegment[] CreateShares()
    {
        var groups = FrequentValues.All;
        var widths = ShareSegment.GetWidths(groups);

        return [..groups.Select((values, index) => new ShareSegment { Values = values, Width = widths[index], Index = index, IsRest = values == FrequentValues.Rest, FilterCommand = FilterCommand })];
    }
}

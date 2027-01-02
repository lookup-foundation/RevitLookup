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
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Represents a member of several objects.
/// </summary>
/// <remarks>The list shows it as a row, the table as a column, and the charts as a card.</remarks>
internal sealed partial class ComparedMemberRow : MemberRowBase
{
    /// <summary>
    ///     The maximum number of the most frequent values that a row shows.
    /// </summary>
    public const int VisibleValueCount = 4;

    private readonly ComparisonStep _step;
    private Distribution? _distribution;
    private FrequentValues? _frequentValues;
    private Dictionary<int, string>? _originalTexts = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ComparedMemberRow" /> class.
    /// </summary>
    /// <param name="step">The step with the set.</param>
    /// <param name="values">The values of the objects.</param>
    public ComparedMemberRow(ComparisonStep step, ComparedMember values) : base(step, values.Declaration)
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
    ///     Gets a value indicating whether Revit hasn't returned a value.
    /// </summary>
    public bool IsPending => Values.ObjectCount == 0;

    /// <summary>
    ///     Gets the values as the window shows them.
    /// </summary>
    public Distribution Distribution => _distribution ??= new Distribution(Values, _step.NumberFormat);

    /// <summary>
    ///     Gets the field that changes the values of the objects, or <see langword="null" />.
    /// </summary>
    /// <remarks>The table shows the field in the cell of <see cref="ObjectTable.EditedRow" />.</remarks>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CommonValue), nameof(HasCommonValue), nameof(CanEdit))]
    public partial ValueEditor? Editor { get; private set; }

    /// <summary>
    ///     Gets the value of all objects or the field that changes it, or <see langword="null" /> if the objects have different values.
    /// </summary>
    public MemberContent? CommonValue => HasCommonValue ? new MemberContent(Values.Frequencies[0].Member, OpenCommand, _step.NumberFormat) { Editor = Editor } : null;

    /// <summary>
    ///     Gets a value indicating whether the row shows <see cref="CommonValue" /> in place of the different values.
    /// </summary>
    public bool HasCommonValue => !Values.IsDifferent || Editor is not null;

    /// <inheritdoc />
    /// <remarks>Revit rejects the change if the member is read-only for one of the objects.</remarks>
    public override bool CanEdit => Editor is null && Values.Frequencies.Any(static frequency => frequency.Member.HasEditedText);

    /// <inheritdoc />
    /// <remarks>In the table, the command acts on the selected objects.</remarks>
    public override bool CanRestore => _step.CanRestore(this);

    /// <summary>
    ///     Gets the texts that write the values before the first change in the window, with the index of each object.
    /// </summary>
    /// <value><see langword="null" /> if the window has only a part of a changed text.</value>
    public IReadOnlyDictionary<int, string>? OriginalTexts => _originalTexts;

    /// <summary>
    ///     Gets a value indicating whether each object has another value.
    /// </summary>
    /// <remarks>The property returns <see langword="false" /> for a few objects, because a person compares them by their values.</remarks>
    public bool HasOnlyUniqueValues => Distribution is { IsUnique: true, ValueCount: > VisibleValueCount };

    /// <summary>
    ///     Gets the most frequent values and the group with the other ones, or an empty list if the most frequent values describe less than half of the objects.
    /// </summary>
    public IReadOnlyList<DistributionSegment> Segments => HasSegments ? CreateSegments() : [];

    /// <summary>
    ///     Gets the smallest and the largest number, or <see langword="null" /> if the row shows <see cref="Segments" /> or the values aren't numbers.
    /// </summary>
    public string? Range => Values.IsDifferent && !HasSegments && Distribution.Numbers is { NumberCount: > 1 } numbers ? $"{numbers.FormatResult(numbers.Minimum, _step.NumberFormat)} – {numbers.FormatResult(numbers.Maximum, _step.NumberFormat)}" : null;

    /// <summary>
    ///     Gets the text with the number of the different values, or an empty text if the row shows <see cref="Segments" />.
    /// </summary>
    public string Summary => Values.IsDifferent && !HasSegments ? Distribution.CountText : string.Empty;

    /// <inheritdoc />
    /// <remarks>The values of the group with the other ones aren't visible.</remarks>
    protected override IEnumerable<string?> ValueTexts
    {
        get
        {
            if (!Values.IsDifferent)
            {
                return [ValueFormatter.FormatText(Values.Frequencies[0].Member, _step.NumberFormat)];
            }

            return HasSegments ? FrequentValues.Values.Select(static string? (value) => value.Text) : [Range];
        }
    }

    /// <inheritdoc />
    protected override IEnumerable<string?> HiddenTexts => [..base.HiddenTexts, Values.IsDifferent ? null : Values.Frequencies[0].CompleteText];

    /// <summary>
    ///     Gets the chart of the values, or <see langword="null" /> if the objects have one value or most of them have a separate value.
    /// </summary>
    public ChartContent? Chart => Values.IsDifferent && ChartFactory.HasGroups(this) ? ChartFactory.Create(_step, this, ChartMeasure.ObjectCount, VisibleValueCount) : null;

    /// <summary>
    ///     Gets the chart in the header of the table, or <see langword="null" /> if the most frequent values describe less than half of the objects.
    /// </summary>
    public ChartContent? HeaderChart => ChartFactory.CreateHeader(_step, this);

    /// <summary>
    ///     Gets the text in place of <see cref="HeaderChart" />, or <see langword="null" /> if the header has a chart or the objects have a few values.
    /// </summary>
    public string? HeaderText => Distribution.ValueCount > VisibleValueCount && HeaderChart is null ? Distribution.CountText : null;

    /// <summary>
    ///     Gets or sets a value indicating whether the table has a column for the member.
    /// </summary>
    public bool IsColumn
    {
        get => _step.Table.IsColumn(this);
        set => _step.Table.SetColumnVisibility(this, value);
    }

    /// <inheritdoc />
    /// <remarks>The values open as an object, a collection, or a set.</remarks>
    public override bool CanOpen => Values.HasObjects || Values.Frequencies is [{ CanOpen: true }];

    private FrequentValues FrequentValues => _frequentValues ??= Distribution.GetFrequentValues(VisibleValueCount);

    private bool HasSegments => Values.IsDifferent && !HasOnlyUniqueValues && FrequentValues.HasMostObjects;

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
    ///     Shows the values after a change.
    /// </summary>
    /// <param name="values">The values of the objects.</param>
    /// <param name="previousMembers">The member with its previous value for the index of each changed object.</param>
    public void ShowChange(ComparedMember values, IReadOnlyDictionary<int, InspectedMember?> previousMembers)
    {
        foreach (var (objectIndex, member) in previousMembers)
        {
            if (member is not { EditedText: { } text, Value: not TextValue { IsCut: true } })
            {
                _originalTexts = null;
                break;
            }

            _originalTexts?.TryAdd(objectIndex, text);
        }

        Show(values);
    }

    /// <summary>
    ///     Shows the field in place of the values until a person completes the change.
    /// </summary>
    /// <param name="editor">The field.</param>
    public void Show(ValueEditor editor)
    {
        Editor = editor;
        editor.Closed += (_, _) => Editor = null;
    }

    /// <inheritdoc />
    public override Task EditAsync()
    {
        return _step.EditAsync(this);
    }

    /// <inheritdoc />
    public override Task RestoreAsync()
    {
        return _step.RestoreAsync(this);
    }

    /// <summary>
    ///     Shows the values again after a change of their number or of the settings.
    /// </summary>
    public void Update()
    {
        _distribution = null;
        _frequentValues = null;
        OnPropertyChanged(nameof(Values));
        OnPropertyChanged(nameof(IsPending));
        OnPropertyChanged(nameof(Distribution));
        OnPropertyChanged(nameof(CommonValue));
        OnPropertyChanged(nameof(HasCommonValue));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(Segments));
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

    /// <inheritdoc />
    public override bool TryOpen(bool isNewWindow)
    {
        if (!CanOpen)
        {
            return false;
        }

        _step.OpenValues(this, isNewWindow);

        return true;
    }

    /// <summary>
    ///     Opens the objects with some of the values.
    /// </summary>
    /// <param name="values">The values.</param>
    [RelayCommand]
    public void Filter(ValueGroup values)
    {
        _step.Navigator.Filter(this, values, isNewWindow: false);
    }

    /// <summary>
    ///     Opens the objects with some of the values in a new window.
    /// </summary>
    /// <param name="values">The values.</param>
    [RelayCommand]
    private void FilterInNewWindow(ValueGroup values)
    {
        _step.Navigator.Filter(this, values, isNewWindow: true);
    }

    private DistributionSegment[] CreateSegments()
    {
        var groups = FrequentValues.All;
        var widths = DistributionSegment.GetWidths(groups);

        return [..groups.Select((values, index) => new DistributionSegment { Values = values, Width = widths[index], Index = index, IsRest = values == FrequentValues.Rest, FilterCommand = FilterCommand, FilterInNewWindowCommand = FilterInNewWindowCommand })];
    }
}

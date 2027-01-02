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

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Comparison.Charts;

/// <summary>
///     Selects the members of a set that a chart shows.
/// </summary>
/// <param name="step">The step with the set.</param>
/// <param name="barCount">The number of the bars in a card.</param>
/// <remarks>
///     A member has no chart if all objects have the same value or if most of them have a separate value.
///     Two members that divide the objects into the same groups have one chart.
/// </remarks>
internal sealed partial class ComparisonCharts(ComparisonStep step, int barCount) : ObservableObject
{
    private readonly Dictionary<string, ChartCard> _summaryCards = [];
    private readonly Dictionary<MemberKey, ChartCard> _memberCards = [];

    /// <summary>
    ///     <see langword="true" /> if the measure changes the length of a bar; otherwise, <see langword="false" />.
    /// </summary>
    private bool _hasMeasuredBars;

    /// <summary>
    ///     Gets the cards in the order of the window.
    /// </summary>
    public IReadOnlyList<ChartCard> Cards { get; private set; } = [];

    /// <summary>
    ///     Gets or sets the scroll position of the cards for the return to the step.
    /// </summary>
    public double ScrollOffset { get; set; }

    /// <summary>
    ///     Gets the meanings of the length of a bar.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMeasures))]
    public partial IReadOnlyList<ChartMeasure> Measures { get; private set; } = [ChartMeasure.ObjectCount];

    /// <summary>
    ///     Gets or sets the selected meaning of the length of a bar.
    /// </summary>
    [ObservableProperty]
    public partial ChartMeasure? SelectedMeasure { get; set; } = ChartMeasure.ObjectCount;

    /// <summary>
    ///     Gets a value indicating whether a person can select the meaning of the length of a bar.
    /// </summary>
    public bool HasMeasures => Measures.Count > 1 && _hasMeasuredBars;

    /// <summary>
    ///     Gets the text with the number of the members with a common value, or an empty text if no member has one.
    /// </summary>
    public string CommonMembers { get; private set; } = string.Empty;

    /// <summary>
    ///     Gets the names of the members whose value is different for each object.
    /// </summary>
    public IReadOnlyList<string> UniqueMembers { get; private set; } = [];

    /// <summary>
    ///     Selects the charts again.
    /// </summary>
    /// <param name="members">The members in the order of the list.</param>
    /// <param name="groups">The branches of the set in the tree.</param>
    public void Update(IReadOnlyList<ComparedMemberRow> members, IReadOnlyList<ObjectGroup> groups)
    {
        var measure = SelectedMeasure ?? ChartMeasure.ObjectCount;
        var chartMembers = members.Where(member => FindRetainedPosition(member) is not null || member.Values.IsDifferent && ChartFactory.HasGroups(member)).ToArray();
        ComparedMemberRow[] commonMembers = [..members.Where(member => member.Values.HasOneValue)];
        CommonMembers = commonMembers.Length > 0 ? RowCountFormat.Find(commonMembers).Format(commonMembers.Length) : string.Empty;
        UniqueMembers = [..members.Where(member => member.HasOnlyUniqueValues && !ChartFactory.HasGroups(member)).Select(member => member.Name).Distinct()];

        var partitions = new List<Partition>();
        if (groups.Count > 1)
        {
            partitions.Add(CreateContents(groups));
        }

        foreach (var member in chartMembers)
        {
            var partition = new Partition(member, member.Values.Frequencies.Count, member.Values.GetValueIndex);

            if (FindRetainedPosition(member) is null && !member.Distribution.HasRanges && partitions.Find(other => HasSameGroups(partition, other)) is { } samePartition)
            {
                samePartition.SameMembers.Add(member.Name);
            }
            else
            {
                partitions.Add(partition);
            }
        }

        _hasMeasuredBars = partitions.Count > 0;
        Cards =
        [
            ..partitions.OrderBy(partition => partition.Member is { } member ? FindRetainedPosition(member) ?? int.MaxValue : -1).ThenBy(GetRank).Select(partition => partition.Member is { } member ? ShowMember(partition, member, measure) : ShowContents(partition, groups, measure)),
            ..ShowEmptyParameters(members)
        ];

        OnPropertyChanged(nameof(HasMeasures));
    }

    /// <summary>
    ///     Selects the quantities whose sums the bars can show.
    /// </summary>
    /// <param name="members">The members in the order of the list.</param>
    public void ShowMeasures(IReadOnlyList<ComparedMemberRow> members)
    {
        ChartMeasure[] measures = [ChartMeasure.ObjectCount, ..members.Where(member => ChartMeasure.IsQuantity(member.Values)).Select(member => new ChartMeasure(member.Values))];
        var selectedKey = SelectedMeasure?.Member?.Key;

        if (!measures.SequenceEqual(Measures))
        {
            Measures = measures;
        }

        SelectedMeasure = Measures.FirstOrDefault(measure => measure.Member?.Key == selectedKey) ?? Measures[0];
    }

    partial void OnSelectedMeasureChanged(ChartMeasure? value)
    {
        if (value is not null && step.Layout is ComparisonLayout.Charts)
        {
            step.UpdateRows();
        }
    }

    private int? FindRetainedPosition(ComparedMemberRow member)
    {
        return step.Layout is ComparisonLayout.Charts ? step.FindRetainedPosition(member) : null;
    }

    private static int GetRank(Partition partition)
    {
        return partition.Member switch
        {
            null => 0,
            { Distribution.HasRanges: true } => 1,
            { } member when ChartFactory.IsDirection(member.Values) => 2,
            _ => 3
        };
    }

    private ChartCard ShowMember(Partition partition, ComparedMemberRow member, ChartMeasure measure)
    {
        var distribution = member.Distribution;
        var numbers = distribution.HasRanges ? distribution.Numbers : null;
        var summary = new ChartSummary(() => ChartFactory.Create(step, member, measure, barCount))
        {
            CountText = distribution.CountText,
            Average = numbers?.FormatResult(numbers.Average, step.NumberFormat),
            Sum = numbers?.FormatResult(numbers.Sum, step.NumberFormat),
            SameMembers = partition.CreateText(member.Name)
        };

        if (_memberCards.TryGetValue(member.Values.Key, out var card) && card.Member == member)
        {
            card.Summary = summary;
        }
        else
        {
            card = new ChartCard(step, member.Name, member, summary);
            _memberCards[member.Values.Key] = card;
        }

        return card;
    }

    private ChartCard ShowContents(Partition partition, IReadOnlyList<ObjectGroup> groups, ChartMeasure measure)
    {
        return ShowSummary("Contents", new ChartSummary(CreateContent)
        {
            CountText = groups.Count.ToString("N0", CultureInfo.InvariantCulture),
            SameMembers = partition.CreateText(name: null)
        });

        ChartContent CreateContent()
        {
            var sums = GetGroupSums(groups, measure);
            var indexes = Enumerable.Range(0, groups.Count).OrderByDescending(index => sums[index]).ToArray();

            var visibleCount = groups.Count - 1 <= barCount ? groups.Count : barCount;
            var bars = indexes.Take(visibleCount).Select(index => new ChartBar { Name = groups[index].Name, Value = sums[index], Open = _ => step.OpenBranch(groups[index]) }).ToList();

            if (indexes.Skip(visibleCount).ToHashSet() is { Count: > 0 } otherIndexes)
            {
                var name = string.Create(CultureInfo.InvariantCulture, $"{otherIndexes.Count:N0} other branches");
                bars.Add(new ChartBar { Name = name, Value = otherIndexes.Sum(index => sums[index]), Open = isNewWindow => step.Navigator.OpenPart(name, index => otherIndexes.Contains(partition.GetIndex(index)), isNewWindow) });
            }

            return new ChartContent { Bars = bars, Maximum = sums.Sum(), Format = measure.CreateFormat(step.NumberFormat) };
        }
    }

    private double[] GetGroupSums(IReadOnlyList<ObjectGroup> groups, ChartMeasure measure)
    {
        if (measure.Member is not { } member)
        {
            return [..groups.Select(group => (double)group.ObjectCount)];
        }

        var sums = new double[groups.Count];
        var groupIndexes = CreateGroupIndexes(groups);
        for (var index = 0; index < step.Comparison.ObjectCount; index++)
        {
            if (step.Comparison.IsRead(index) && groupIndexes[index] < groups.Count)
            {
                sums[groupIndexes[index]] += member.Frequencies[member.GetValueIndex(index)].Number ?? 0;
            }
        }

        return sums;
    }

    private IEnumerable<ChartCard> ShowEmptyParameters(IReadOnlyList<ComparedMemberRow> members)
    {
        var parameters = members.Where(member => member.Declaration is { Kind: MemberKind.Parameter, CanWrite: true }).Select(member => (Member: member, Values: FindEmptyValues(member.Values))).Where(item => item.Values.ObjectCount > 0).OrderByDescending(item => item.Values.ObjectCount).ToArray();
        if (parameters.Length == 0)
        {
            yield break;
        }

        yield return ShowSummary("Empty parameters", new ChartSummary(CreateContent)
        {
            CountText = parameters.Length.ToString("N0", CultureInfo.InvariantCulture),
            RestText = parameters.Length > barCount ? string.Create(CultureInfo.InvariantCulture, $"And {parameters.Length - barCount:N0} parameters") : null
        });

        ChartContent CreateContent()
        {
            return new ChartContent
            {
                Bars = [..parameters.Take(barCount).Select(item => new ChartBar { Name = item.Member.Name, Value = item.Values.ObjectCount, Open = step.Navigator.CreateFilter(item.Member, item.Values) })],
                Maximum = step.Comparison.ReadCount,
                Format = ChartMeasure.ObjectCount.CreateFormat(NumberFormat.AllDigits)
            };
        }
    }

    private static ValueGroup FindEmptyValues(ComparedMember member)
    {
        var frequencies = member.Frequencies.Index().Where(frequency => frequency.Item.Member.Value is NullValue or TextValue { Text.Length: 0 }).ToArray();

        return new ValueGroup { Text = "null", ObjectCount = frequencies.Sum(frequency => frequency.Item.ObjectCount), ValueIndexes = [..frequencies.Select(frequency => frequency.Index)] };
    }

    private ChartCard ShowSummary(string name, ChartSummary summary)
    {
        if (_summaryCards.TryGetValue(name, out var card))
        {
            card.Summary = summary;
        }
        else
        {
            card = new ChartCard(step, name, member: null, summary);
            _summaryCards[name] = card;
        }

        return card;
    }

    private Partition CreateContents(IReadOnlyList<ObjectGroup> groups)
    {
        var groupIndexes = CreateGroupIndexes(groups);

        return new Partition(Member: null, groups.Count, index => groupIndexes[index]);
    }

    private int[] CreateGroupIndexes(IReadOnlyList<ObjectGroup> groups)
    {
        var groupIndexes = new int[step.Comparison.ObjectCount];
        Array.Fill(groupIndexes, groups.Count);
        var start = 0;

        foreach (var (groupIndex, group) in groups.Index())
        {
            var count = Math.Min(group.ObjectCount, groupIndexes.Length - start);
            Array.Fill(groupIndexes, groupIndex, start, count);
            start += count;
        }

        return groupIndexes;
    }

    private bool HasSameGroups(Partition partition, Partition other)
    {
        if (partition.GroupCount != other.GroupCount)
        {
            return false;
        }

        var otherIndexes = new int?[partition.GroupCount + 1];
        for (var index = 0; index < step.Comparison.ObjectCount; index++)
        {
            if (step.Comparison.IsRead(index) && (otherIndexes[partition.GetIndex(index)] ??= other.GetIndex(index)) != other.GetIndex(index))
            {
                return false;
            }
        }

        var knownIndexes = otherIndexes.OfType<int>().ToArray();

        return knownIndexes.Distinct().Count() == knownIndexes.Length;
    }

    /// <summary>
    ///     Represents a division of the objects into groups.
    /// </summary>
    /// <param name="Member">The member, or <see langword="null" /> for the branches of the tree.</param>
    /// <param name="GroupCount">The number of the groups.</param>
    /// <param name="GetIndex">The function that returns the group of an object.</param>
    private sealed record Partition(ComparedMemberRow? Member, int GroupCount, Func<int, int> GetIndex)
    {
        /// <summary>
        ///     Gets the names of the other members with the same groups.
        /// </summary>
        public List<string> SameMembers { get; } = [];

        /// <summary>
        ///     Creates the text with <see cref="SameMembers" />.
        /// </summary>
        /// <param name="name">The name in the title of the card.</param>
        /// <returns>The text, or <see langword="null" /> if the other members have the same name or don't exist.</returns>
        public string? CreateText(string? name)
        {
            var names = SameMembers.Where(member => member != name).Distinct().ToArray();

            return names.Length == 0 ? null : $"Same groups: {string.Join(", ", names)}";
        }
    }
}

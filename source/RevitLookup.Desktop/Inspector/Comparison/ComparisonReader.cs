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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Reads the descriptions and the values of the objects of a set.
/// </summary>
/// <param name="objectReader">The reader of the objects.</param>
/// <param name="timeProvider">The clock of the requests.</param>
internal sealed class ComparisonReader(ObjectReader objectReader, TimeProvider timeProvider) : ItemRowReader
{
    private AdditionalMembers? _additionalMembers;
    private int _portionSize = 1;

    /// <summary>
    ///     Gets or sets the comparison that receives the values.
    /// </summary>
    public required ObjectComparison Comparison
    {
        get;
        set
        {
            field = value;
            _additionalMembers = null;
        }
    }

    /// <summary>
    ///     Orders objects by their distance in the set.
    /// </summary>
    /// <param name="rows">The objects in the order of the set.</param>
    /// <returns>The same objects. The first of them represent the whole set, because their distances are almost equal.</returns>
    /// <remarks>
    ///     The objects of one type often follow each other, and the first shares would describe only this type.
    ///     The <see href="https://en.wikipedia.org/wiki/Low-discrepancy_sequence#Additive_recurrence">additive recurrence</see> with the golden ratio distributes the objects.
    /// </remarks>
    public static IEnumerable<ItemRow> Spread(IReadOnlyList<ItemRow> rows)
    {
        var step = Math.Max((int)(rows.Count * (double.Sqrt(5) - 1) / 2), 1);
        while (GetGreatestCommonDivisor(step, rows.Count) > 1)
        {
            step++;
        }

        for (long position = 0; position < rows.Count; position++)
        {
            yield return rows[(int)(position * step % rows.Count)];
        }
    }

    /// <summary>
    ///     Reads the rows that have no values.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    public async Task ReadUnreadAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        var unreadRows = rows.Where(row => row.IsUnread).ToArray();

        while (unreadRows.Length > 0)
        {
            await ReadAsync(SelectNextRows(unreadRows), cancellationToken);
            unreadRows = [..unreadRows.Where(row => row.IsUnread)];
        }
    }

    /// <summary>
    ///     Reads the descriptions of objects without their values.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="includesUnread"><see langword="true" /> to read each object; <see langword="false" /> to use the objects that Revit already returned.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the objects that Revit returned.
    /// </returns>
    public async Task<IReadOnlyList<InspectedObject>> DescribeAsync(IReadOnlyList<ItemRow> rows, bool includesUnread, CancellationToken cancellationToken)
    {
        // The reading of the values continues independently, and it requires the state of the rows
        var unreadRows = includesUnread ? rows.Where(row => row.Item is null).Select(row => new ItemRow(row.Index, row.ObjectId, content: null, static (_, _) => { })).ToArray() : [];
        await new ItemReader(objectReader, timeProvider).ReadUnreadAsync(unreadRows, cancellationToken);
        var descriptions = unreadRows.Where(row => row.Item is not null).ToDictionary(row => row.Index, row => row.Item!);

        return [..rows.Select(row => row.Item ?? descriptions.GetValueOrDefault(row.Index)).OfType<InspectedObject>()];
    }

    /// <inheritdoc />
    protected override async Task ReadAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        var timer = new ResponseTimer(timeProvider);
        await ReadReadableAsync(rows, portion => ReadContentAsync(portion, timer, cancellationToken));

        // The response contains only the objects that fit into the time limit, and the names of the other ones are useless
        var readCount = rows.Count(row => !row.IsUnread);
        _portionSize = readCount < rows.Count || timer.Elapsed > ObjectReader.PortionTime ? Math.Max(readCount, 1) : Math.Max(rows.Count * 2, _portionSize);
    }

    /// <inheritdoc />
    protected override ItemRow[] SelectNextRows(IEnumerable<ItemRow> rows)
    {
        return rows.Take(_portionSize).ToArray();
    }

    private async Task ReadContentAsync(IReadOnlyList<ItemRow> rows, ResponseTimer timer, CancellationToken cancellationToken)
    {
        var comparison = Comparison;
        var descriptions = rows.Zip(await objectReader.DescribeAsync([..rows.Select(row => row.ObjectId)], cancellationToken, timer)).ToArray();

        // A variant with an exception has no members
        foreach (var (row, variant) in descriptions.Where(item => item.Second.Exception is not null && comparison == Comparison))
        {
            row.Show(variant, objectReader.DecimalDigitCount);
        }

        (ItemRow Row, InspectedObject Object)[] objects = [..descriptions.Where(static item => item.Second.Exception is null)];
        if (objects.Length == 0)
        {
            return;
        }

        var objectIds = Array.ConvertAll(objects, static item => item.Row.ObjectId);
        var results = await objectReader.CompareAsync(objectIds, memberPaths: null, cancellationToken, timer);
        var additionalMembers = await FindAdditionalMembersAsync(comparison, objectIds[0], cancellationToken);
        var additionalResults = additionalMembers.InstancePaths.Count > 0 ? await objectReader.CompareAsync(objectIds, additionalMembers.InstancePaths, cancellationToken, timer) : null;

        for (var position = 0; position < objects.Length && comparison == Comparison; position++)
        {
            var publicMembers = results[position].Members;
            var instanceMembers = additionalResults?[position].Members ?? [];

            // The next request reads an object without values together with the following ones
            if (position > 0 && (HasNoValues(publicMembers) || HasNoValues(instanceMembers)))
            {
                continue;
            }

            var members = additionalMembers.Combine(
                await CompleteAsync(objectIds[position], publicMembers, timer, cancellationToken),
                await CompleteAsync(objectIds[position], instanceMembers, timer, cancellationToken),
                await ReadStaticMembersAsync(additionalMembers, objects[position].Object.Type, objectIds[position], cancellationToken));

            // The units or the model changed after the request
            if (comparison == Comparison)
            {
                Show(objects[position].Row, objects[position].Object, members);
            }
        }
    }

    private async Task<AdditionalMembers> FindAdditionalMembersAsync(ObjectComparison comparison, string objectId, CancellationToken cancellationToken)
    {
        if (_additionalMembers is { } knownMembers && comparison == Comparison)
        {
            return knownMembers;
        }

        var declarations = AdditionalMembers.RequiresDeclarations(comparison.Filter) ? await objectReader.GetMembersAsync(objectId, cancellationToken) : [];
        var additionalMembers = new AdditionalMembers(comparison.Filter, declarations);
        if (comparison == Comparison)
        {
            _additionalMembers = additionalMembers;
        }

        return additionalMembers;
    }

    // The value of a static member is the same for each object of a class
    private async Task<IReadOnlyList<InspectedMember>> ReadStaticMembersAsync(AdditionalMembers additionalMembers, string type, string objectId, CancellationToken cancellationToken)
    {
        if (additionalMembers.StaticPaths.Count == 0)
        {
            return [];
        }

        if (!additionalMembers.StaticMembers.TryGetValue(type, out var members))
        {
            members = await CompleteAsync(objectId, await objectReader.CompareAsync(objectId, additionalMembers.StaticPaths, cancellationToken), timer: null, cancellationToken);
            additionalMembers.StaticMembers[type] = members;
        }

        return members;
    }

    private static bool HasNoValues(IReadOnlyList<InspectedMember> members)
    {
        return members.Any(static member => member.State is MemberState.Pending) && members.All(static member => member.State is not (MemberState.Evaluated or MemberState.Failed));
    }

    private async Task<IReadOnlyList<InspectedMember>> CompleteAsync(string objectId, IReadOnlyList<InspectedMember> members, ResponseTimer? timer, CancellationToken cancellationToken)
    {
        if (members.All(static member => member.State is not MemberState.Pending))
        {
            return members;
        }

        var completeMembers = members.ToArray();

        while (true)
        {
            var positions = Enumerable.Range(0, completeMembers.Length).Where(position => completeMembers[position].State is MemberState.Pending).ToArray();
            if (positions.Length == 0)
            {
                return completeMembers;
            }

            var portion = await objectReader.CompareAsync(objectId, positions.Select(position => completeMembers[position].Path).ToArray(), cancellationToken, timer);
            foreach (var (position, member) in positions.Zip(portion))
            {
                completeMembers[position] = member;
            }
        }
    }

    private void Show(ItemRow row, InspectedObject inspectedObject, IReadOnlyList<InspectedMember> members)
    {
        Comparison.Add(row.Index, inspectedObject, members);
        row.Show(inspectedObject, objectReader.DecimalDigitCount);
    }

    private static int GetGreatestCommonDivisor(int first, int second)
    {
        while (second != 0)
        {
            (first, second) = (second, first % second);
        }

        return first;
    }
}

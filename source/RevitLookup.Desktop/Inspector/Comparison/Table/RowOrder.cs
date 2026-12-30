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
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Inspector.Comparison.Shares;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Comparison.Table;

/// <summary>
///     Represents the order of the objects in the table.
/// </summary>
/// <param name="Member">The member with the values, or <see langword="null" /> for the names and the quantities of the objects.</param>
/// <param name="IsDescending"><see langword="true" /> if the largest value is first; otherwise, <see langword="false" />.</param>
internal sealed record RowOrder(MemberKey? Member, bool IsDescending)
{
    /// <summary>
    ///     Sorts objects.
    /// </summary>
    /// <param name="rows">The objects in the order of the set.</param>
    /// <param name="comparison">The values of the objects.</param>
    /// <returns>The sorted objects. The objects without a value are last in both directions, and equal values have the order of the set.</returns>
    public ItemRow[] Sort(IReadOnlyList<ItemRow> rows, ObjectComparison comparison)
    {
        var ranks = Member is null ? GetNameRanks(rows) : GetValueRanks(rows, comparison, Member);
        var keys = new long[rows.Count];

        for (var position = 0; position < rows.Count; position++)
        {
            // The position in the lower half of the key makes the sort stable
            var rank = ranks[position] is { } value ? IsDescending ? int.MaxValue - 1 - value : value : int.MaxValue;
            keys[position] = ((long)rank << 32) | (uint)position;
        }

        var sortedRows = rows.ToArray();
        Array.Sort(keys, sortedRows);

        return sortedRows;
    }

    private static int?[] GetNameRanks(IReadOnlyList<ItemRow> rows)
    {
        var ranks = new int?[rows.Count];
        var positions = Enumerable.Range(0, rows.Count).Where(position => rows[position].Item is not null).OrderBy(position => rows[position].Name, StringComparer.OrdinalIgnoreCase).ThenBy(position => rows[position].Item!.Quantity?.InternalValue);
        var rank = -1;
        var previousItem = default(InspectedObject);

        foreach (var position in positions)
        {
            var item = rows[position].Item!;
            if (!string.Equals(previousItem?.Name, item.Name, StringComparison.OrdinalIgnoreCase) || previousItem?.Quantity?.InternalValue != item.Quantity?.InternalValue)
            {
                previousItem = item;
                rank++;
            }

            ranks[position] = rank;
        }

        return ranks;
    }

    private static int?[] GetValueRanks(IReadOnlyList<ItemRow> rows, ObjectComparison comparison, MemberKey key)
    {
        var ranks = new int?[rows.Count];
        if (comparison.Find(key) is not { } member)
        {
            return ranks;
        }

        // The number of the different values is often much smaller than the number of the objects
        var shareRanks = new int?[member.Shares.Count];
        var sortedShares = Enumerable.Range(0, member.Shares.Count).Where(index => HasText(member.Shares[index])).OrderBy(index => GetNumber(member.Shares[index])).ThenBy(index => GetText(member.Shares[index]), StringComparer.OrdinalIgnoreCase);

        foreach (var (rank, shareIndex) in sortedShares.Index())
        {
            shareRanks[shareIndex] = rank;
        }

        for (var position = 0; position < rows.Count; position++)
        {
            var objectIndex = rows[position].Index;
            ranks[position] = comparison.IsRead(objectIndex) ? shareRanks[member.GetShareIndex(objectIndex)] : null;
        }

        return ranks;
    }

    private static bool HasText(ValueShare share)
    {
        return share.Member.Value is not (null or NullValue or VoidValue or InvalidElementIdValue);
    }

    // The texts follow the numbers
    private static double GetNumber(ValueShare share)
    {
        return share.Member.Value switch
        {
            NumberValue number => number.Value,
            QuantityValue quantity => quantity.InternalValue,
            ObjectValue { Quantity: { } quantity } => quantity.InternalValue,
            VectorValue vector => vector.X,
            _ => double.PositiveInfinity
        };
    }

    private static string? GetText(ValueShare share)
    {
        return share.Member.Value?.Text;
    }
}

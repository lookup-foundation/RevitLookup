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

using System.Collections.Immutable;
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Comparison.Table;

/// <summary>
///     Represents the columns that a person showed, hid, and moved.
/// </summary>
/// <remarks>The choices apply to each set that has the members.</remarks>
internal sealed record ColumnOptions
{
    private ImmutableDictionary<MemberKey, bool> _choices = ImmutableDictionary<MemberKey, bool>.Empty;
    private ImmutableList<ColumnMove> _moves = [];

    /// <summary>
    ///     Gets the columns without a choice of a person.
    /// </summary>
    public static ColumnOptions Default { get; } = new();

    /// <summary>
    ///     Gets a value indicating whether a person hid a column.
    /// </summary>
    public bool HasHiddenColumns => _choices.ContainsValue(false);

    /// <summary>
    ///     Finds the choice of a person for a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if a person showed the member, <see langword="false" /> if a person hid it, or <see langword="null" /> without a choice.</returns>
    public bool? FindChoice(MemberKey member)
    {
        return _choices.TryGetValue(member, out var isVisible) ? isVisible : null;
    }

    /// <summary>
    ///     Shows or hides a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="isVisible"><see langword="true" /> to show the member; <see langword="false" /> to hide it.</param>
    /// <returns>The <see cref="ColumnOptions" /> with the choice.</returns>
    public ColumnOptions Choose(MemberKey member, bool isVisible)
    {
        return this with { _choices = _choices.SetItem(member, isVisible) };
    }

    /// <summary>
    ///     Shows each hidden member again.
    /// </summary>
    /// <returns>The <see cref="ColumnOptions" /> without hidden members.</returns>
    public ColumnOptions ShowAll()
    {
        return this with { _choices = _choices.RemoveRange(_choices.Where(choice => !choice.Value).Select(choice => choice.Key)) };
    }

    /// <summary>
    ///     Moves a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="previousMember">The member on the left side, or <see langword="null" /> for the first position.</param>
    /// <returns>The <see cref="ColumnOptions" /> with the new position.</returns>
    public ColumnOptions Move(MemberKey member, MemberKey? previousMember)
    {
        return this with { _moves = _moves.RemoveAll(move => move.Member == member).Add(new ColumnMove { Member = member, PreviousMember = previousMember }) };
    }

    /// <summary>
    ///     Applies the moves of a person.
    /// </summary>
    /// <param name="members">The members in the order of the list.</param>
    /// <returns>The members in the order of the columns.</returns>
    public IReadOnlyList<ComparedRow> Arrange(IEnumerable<ComparedRow> members)
    {
        var columns = members.ToList();

        foreach (var move in _moves)
        {
            var index = columns.FindIndex(column => column.Values.Key == move.Member);
            var previousIndex = columns.FindIndex(column => column.Values.Key == move.PreviousMember);

            // A set can have only one of the two members
            if (index < 0 || previousIndex < 0 && move.PreviousMember is not null)
            {
                continue;
            }

            var column = columns[index];
            columns.RemoveAt(index);
            columns.Insert(previousIndex < index ? previousIndex + 1 : previousIndex, column);
        }

        return columns;
    }

    private sealed record ColumnMove
    {
        public required MemberKey Member { get; init; }

        public required MemberKey? PreviousMember { get; init; }
    }
}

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

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Represents the members that are first in the list of each object.
/// </summary>
internal sealed record PinnedMembers
{
    /// <summary>
    ///     Gets the members in the order in which a person pinned them.
    /// </summary>
    public IReadOnlyList<MemberKey> Members { get; init; } = [];

    /// <summary>
    ///     Finds the pinned members of an object.
    /// </summary>
    /// <param name="members">The members of the object.</param>
    /// <typeparam name="TRow">The type of the rows with the members.</typeparam>
    /// <returns>The pinned members in the order in which a person pinned them.</returns>
    public IEnumerable<TRow> Find<TRow>(IReadOnlyList<TRow> members) where TRow : DeclaredRow
    {
        return Members.SelectMany(key => members.Where(member => IsMatch(key, member))).Distinct();
    }

    /// <summary>
    ///     Adds a member or removes a pinned one.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The <see cref="PinnedMembers" /> with the change.</returns>
    public PinnedMembers Toggle(DeclaredRow member)
    {
        var otherMembers = Members.Where(key => !IsMatch(key, member)).ToArray();

        return new PinnedMembers { Members = otherMembers.Length < Members.Count ? otherMembers : [.. Members, member.Key] };
    }

    // Elements of different classes have the same parameter. The file can contain its name instead of its path
    private static bool IsMatch(MemberKey key, DeclaredRow member)
    {
        return key == member.Key || member.IsParameter && key.Kind == member.Key.Kind && (key.Title == member.Key.Title || key.Title == member.Declaration.Name);
    }
}

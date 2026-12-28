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
    ///     Adds a member or removes a pinned one.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The <see cref="PinnedMembers" /> with the change.</returns>
    public PinnedMembers Toggle(MemberKey member)
    {
        return new PinnedMembers { Members = Members.Contains(member) ? Members.Where(key => key != member).ToArray() : [.. Members, member] };
    }
}

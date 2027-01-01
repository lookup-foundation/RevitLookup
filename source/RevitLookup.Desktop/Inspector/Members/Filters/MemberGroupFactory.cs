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

using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Desktop.Inspector.Members.Filters;

/// <summary>
///     Creates the groups of a list of members.
/// </summary>
/// <param name="memberListState">The order of the members.</param>
/// <param name="kind">The kind of the members.</param>
/// <param name="pinnedMembers">The members of the first group.</param>
internal sealed class MemberGroupFactory(MemberListState memberListState, MemberKindFilter kind, PinnedMembers pinnedMembers)
{
    private const string PinnedGroupName = "Pinned";

    /// <summary>
    ///     The name of the group with the members of <see cref="object" />. The keyword of C# looks like the name of a member.
    /// </summary>
    private const string RootGroupName = "Object";

    /// <summary>
    ///     Arranges members into groups.
    /// </summary>
    /// <param name="members">The members in the order of the classes, first of the base classes and then of the class of the object.</param>
    /// <typeparam name="TRow">The type of the rows with the members.</typeparam>
    /// <returns>The groups with their names and members.</returns>
    public IEnumerable<(string Name, IReadOnlyList<TRow> Members)> CreateGroups<TRow>(IReadOnlyList<TRow> members) where TRow : MemberRowBase
    {
        var pinned = pinnedMembers.Find(members).ToArray();
        var others = members.Except(pinned);
        var groups = memberListState.IsAlphabetical ? CreateAlphabeticalGroup(others) : CreateClassGroups(others);

        if (memberListState.IsReversed)
        {
            groups = groups.Reverse();
        }

        return groups.Prepend((PinnedGroupName, pinned)).Where(group => group.Members.Count > 0);
    }

    private IEnumerable<(string Name, IReadOnlyList<TRow> Members)> CreateAlphabeticalGroup<TRow>(IEnumerable<TRow> members) where TRow : MemberRowBase
    {
        var sortedMembers = members.OrderBy(member => member.Name, StringComparer.OrdinalIgnoreCase);

        yield return (kind.Name, memberListState.IsReversed ? sortedMembers.Reverse().ToArray() : sortedMembers.ToArray());
    }

    private static IEnumerable<(string Name, IReadOnlyList<TRow> Members)> CreateClassGroups<TRow>(IEnumerable<TRow> members) where TRow : MemberRowBase
    {
        return members.GroupBy(member => member.Declaration.Group ?? GetClassName(member.Key.DeclaringType)).Select(group => (group.Key, SortClassMembers(group)));
    }

    private static string GetClassName(string declaringType)
    {
        return declaringType is CSharpTypeName.Root ? RootGroupName : CSharpTypeName.FormatShort(declaringType);
    }

    private static IReadOnlyList<TRow> SortClassMembers<TRow>(IEnumerable<TRow> members) where TRow : MemberRowBase
    {
        return members
            .OrderBy(member => GetRank(member.Key.Kind))
            .ThenBy(member => member.Declaration.Has(MemberModifier.Static))
            .ThenBy(member => member.Declaration.Has(MemberModifier.Private))
            .ThenBy(member => member.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static int GetRank(MemberKind kind)
    {
        return kind switch
        {
            MemberKind.Field => 0,
            MemberKind.Property => 1,
            MemberKind.Method => 2,
            MemberKind.Extension => 3,
            MemberKind.Event => 4,
            _ => 5
        };
    }
}

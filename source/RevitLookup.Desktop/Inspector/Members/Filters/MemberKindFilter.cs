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
using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Desktop.Inspector.Members.Filters;

/// <summary>
///     Represents the kind of the members in a list.
/// </summary>
/// <param name="kind">The kind, or <see langword="null" /> for the members of all kinds.</param>
/// <param name="name">The name of the kind.</param>
internal sealed partial class MemberKindFilter(MemberKind? kind, string name) : ObservableObject
{
    /// <summary>
    ///     Gets the kind of a list that contains only parameters.
    /// </summary>
    public static MemberKindFilter OnlyParameters { get; } = new(MemberKind.Parameter, "Parameters");

    /// <summary>
    ///     Gets the kind, or <see langword="null" /> for the members of all kinds.
    /// </summary>
    public MemberKind? Kind { get; } = kind;

    /// <summary>
    ///     Gets the name of the kind.
    /// </summary>
    public string Name { get; } = name;

    /// <summary>
    ///     Gets the prompt of the search among the members of the kind.
    /// </summary>
    public string SearchPrompt => Kind is MemberKind.Parameter ? "Search parameters" : "Search members";

    /// <summary>
    ///     Gets the text in place of the list without members of the kind.
    /// </summary>
    public string EmptyText => Kind is null ? "No members found" : $"No {Name.ToLowerInvariant()} found";

    /// <summary>
    ///     Gets or sets the number of the members of the open object, or <see langword="null" /> if it is unknown.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMembers))]
    public partial int? Count { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the open object has members of the kind.
    /// </summary>
    public bool HasMembers => Count > 0;

    /// <summary>
    ///     Determines whether a member has the kind.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the member has the kind; otherwise, <see langword="false" />.</returns>
    /// <remarks>If the filter has no kind, <see cref="MemberRowBase.IsInAllMembers" /> selects the members.</remarks>
    public bool Contains(MemberRowBase member)
    {
        return Kind is null ? member.IsInAllMembers : member.Key.Kind == Kind;
    }
}

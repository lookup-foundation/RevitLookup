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

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Represents the filter and the order of the members in one window.
/// </summary>
/// <remarks>The options apply to each object that a person opens.</remarks>
internal sealed partial class MemberListOptions : ObservableObject
{
    private const string RootType = "System.Object";

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberListOptions" /> class.
    /// </summary>
    public MemberListOptions()
    {
        SelectedKind = Kinds[0];
    }

    /// <summary>
    ///     Gets the kinds that a person selects.
    /// </summary>
    public IReadOnlyList<MemberKindFilter> Kinds { get; } =
    [
        new(kind: null, "All members"),
        new(MemberKind.Property, "Properties"),
        new(MemberKind.Method, "Methods"),
        new(MemberKind.Event, "Events"),
        new(MemberKind.Extension, "Extensions")
    ];

    /// <summary>
    ///     Gets or sets the selected kind.
    /// </summary>
    [ObservableProperty]
    public partial MemberKindFilter SelectedKind { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the names set the order in place of the classes.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChanged))]
    public partial bool IsAlphabetical { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the order is reversed.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChanged))]
    public partial bool IsReversed { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the list contains static members.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChanged))]
    public partial bool HasStaticMembers { get; set; } = true;

    /// <summary>
    ///     Gets or sets a value indicating whether the list contains methods that require arguments.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChanged))]
    public partial bool HasMethodsWithParameters { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the list contains non-public members.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChanged))]
    public partial bool HasPrivateMembers { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the list contains fields.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChanged))]
    public partial bool HasFields { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the list contains the members of <see cref="object" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChanged))]
    public partial bool HasRootMembers { get; set; }

    /// <summary>
    ///     Gets a value indicating whether an option differs from its default.
    /// </summary>
    /// <remarks>The list of the kinds shows the selected kind itself.</remarks>
    public bool IsChanged => IsAlphabetical || IsReversed || !HasStaticMembers || HasMethodsWithParameters || HasPrivateMembers || HasFields || HasRootMembers;

    /// <summary>
    ///     Determines whether the options include a member of any kind.
    /// </summary>
    /// <param name="row">The member.</param>
    /// <returns><see langword="true" /> if the options include the member; otherwise, <see langword="false" />.</returns>
    public bool Contains(DeclaredRow row)
    {
        var member = row.Declaration;

        return (HasStaticMembers || !member.Has(MemberAttribute.Static))
               && (HasMethodsWithParameters || member.State is not MemberState.ArgumentsRequired)
               && (HasPrivateMembers || member.Kind is MemberKind.Field || !member.Has(MemberAttribute.Private))
               && (HasFields || member.Kind is not MemberKind.Field)
               && (HasRootMembers || member.DeclaringType is not RootType);
    }

    /// <summary>
    ///     Counts the members of each kind.
    /// </summary>
    /// <param name="members">The members that the options include, or <see langword="null" /> if a message replaces the list.</param>
    public void UpdateCounts(IReadOnlyCollection<DeclaredRow>? members)
    {
        foreach (var kind in Kinds)
        {
            kind.Count = members?.Count(kind.Contains);
        }
    }

    /// <summary>
    ///     Changes the options that exclude a member.
    /// </summary>
    /// <param name="row">The member.</param>
    public void Include(DeclaredRow row)
    {
        var member = row.Declaration;

        HasStaticMembers |= member.Has(MemberAttribute.Static);
        HasMethodsWithParameters |= member.State is MemberState.ArgumentsRequired;
        HasPrivateMembers |= member.Kind is not MemberKind.Field && member.Has(MemberAttribute.Private);
        HasFields |= member.Kind is MemberKind.Field;
        HasRootMembers |= member.DeclaringType is RootType;

        if (!SelectedKind.Contains(row))
        {
            SelectedKind = Kinds[0];
        }
    }

    /// <summary>
    ///     Copies the options of another window.
    /// </summary>
    /// <param name="source">The options of the window.</param>
    public void CopyFrom(MemberListOptions source)
    {
        SelectedKind = Kinds.Single(kind => kind.Kind == source.SelectedKind.Kind);
        IsAlphabetical = source.IsAlphabetical;
        IsReversed = source.IsReversed;
        HasStaticMembers = source.HasStaticMembers;
        HasMethodsWithParameters = source.HasMethodsWithParameters;
        HasPrivateMembers = source.HasPrivateMembers;
        HasFields = source.HasFields;
        HasRootMembers = source.HasRootMembers;
    }

    /// <summary>
    ///     Returns the options to their defaults.
    /// </summary>
    [RelayCommand]
    private void Reset()
    {
        var selectedKind = SelectedKind;
        CopyFrom(new MemberListOptions());
        SelectedKind = selectedKind;
    }
}

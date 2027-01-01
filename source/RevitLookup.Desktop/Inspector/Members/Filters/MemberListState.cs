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
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Inspector.Members.Filters;

/// <summary>
///     Represents the filter and the order of the members in one window.
/// </summary>
/// <remarks>The options apply to each object that a person opens. The settings contain the choices of a person for the next window except the kind.</remarks>
internal sealed partial class MemberListState : ObservableObject
{
    private readonly SettingsFile<MemberListSettings> _settings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberListState" /> class.
    /// </summary>
    /// <param name="settings">The settings with the options for the next windows.</param>
    public MemberListState(SettingsFile<MemberListSettings> settings)
    {
        _settings = settings;
        SelectedKind = Kinds[0];
        Settings = settings.Current;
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
    ///     Gets the options of this window.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAlphabetical), nameof(IsReversed), nameof(HasStaticMembers), nameof(HasMethodsWithParameters), nameof(HasPrivateMembers), nameof(HasFields), nameof(HasRootMembers), nameof(IsChanged))]
    public partial MemberListSettings Settings { get; private set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the order of the members is alphabetical.
    /// </summary>
    public bool IsAlphabetical
    {
        get => Settings.IsAlphabetical;
        set => Update(settings => settings with { IsAlphabetical = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the order is reversed.
    /// </summary>
    public bool IsReversed
    {
        get => Settings.IsReversed;
        set => Update(settings => settings with { IsReversed = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the list contains static members.
    /// </summary>
    public bool HasStaticMembers
    {
        get => Settings.HasStaticMembers;
        set => Update(settings => settings with { HasStaticMembers = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the list contains methods that require arguments.
    /// </summary>
    public bool HasMethodsWithParameters
    {
        get => Settings.HasMethodsWithParameters;
        set => Update(settings => settings with { HasMethodsWithParameters = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the list contains non-public members.
    /// </summary>
    public bool HasPrivateMembers
    {
        get => Settings.HasPrivateMembers;
        set => Update(settings => settings with { HasPrivateMembers = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the list contains fields.
    /// </summary>
    public bool HasFields
    {
        get => Settings.HasFields;
        set => Update(settings => settings with { HasFields = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the list contains the members of <see cref="object" />.
    /// </summary>
    public bool HasRootMembers
    {
        get => Settings.HasRootMembers;
        set => Update(settings => settings with { HasRootMembers = value });
    }

    /// <summary>
    ///     Gets a value indicating whether an option differs from its default.
    /// </summary>
    /// <remarks>The list of the kinds shows the selected kind itself.</remarks>
    public bool IsChanged => IsOrderChanged || HasChangedMembers || HasMethodsWithParameters;

    /// <summary>
    ///     Gets a value indicating whether the order differs from the default one.
    /// </summary>
    public bool IsOrderChanged => IsAlphabetical || IsReversed;

    /// <summary>
    ///     Gets a value indicating whether an option that also applies to several objects adds or removes members.
    /// </summary>
    public bool HasChangedMembers => !HasStaticMembers || HasPrivateMembers || HasFields || HasRootMembers;

    /// <summary>
    ///     Gets the members that a comparison contains in addition to the public instance members.
    /// </summary>
    /// <remarks>A comparison contains no methods with parameters, because they have no values.</remarks>
    public MemberFilter ComparedMembers => new() { IncludeFields = HasFields, IncludePrivateMembers = HasPrivateMembers, IncludeRootMembers = HasRootMembers, IncludeStaticMembers = HasStaticMembers };

    /// <summary>
    ///     Determines whether the options include a member of any kind.
    /// </summary>
    /// <param name="row">The member.</param>
    /// <returns><see langword="true" /> if the options include the member; otherwise, <see langword="false" />.</returns>
    public bool Contains(MemberRowBase row)
    {
        var member = row.Declaration;

        return (HasStaticMembers || !member.Has(MemberAttribute.Static))
               && (HasMethodsWithParameters || member.State is not MemberState.ArgumentsRequired)
               && (HasPrivateMembers || member.Kind is MemberKind.Field || !member.Has(MemberAttribute.Private))
               && (HasFields || member.Kind is not MemberKind.Field)
               && (HasRootMembers || member.DeclaringType is not CSharpTypeName.Root);
    }

    /// <summary>
    ///     Counts the members of each kind.
    /// </summary>
    /// <param name="members">The members that the options include, or <see langword="null" /> if a message replaces the list.</param>
    public void UpdateCounts(IReadOnlyCollection<MemberRowBase>? members)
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
    /// <remarks>The settings don't change.</remarks>
    public void Include(MemberRowBase row)
    {
        var member = row.Declaration;

        Settings = Settings with
        {
            HasStaticMembers = HasStaticMembers || member.Has(MemberAttribute.Static),
            HasMethodsWithParameters = HasMethodsWithParameters || member.State is MemberState.ArgumentsRequired,
            HasPrivateMembers = HasPrivateMembers || member.Kind is not MemberKind.Field && member.Has(MemberAttribute.Private),
            HasFields = HasFields || member.Kind is MemberKind.Field,
            HasRootMembers = HasRootMembers || member.DeclaringType is CSharpTypeName.Root
        };

        if (!SelectedKind.Contains(row))
        {
            SelectedKind = Kinds[0];
        }
    }

    /// <summary>
    ///     Copies the options of another window.
    /// </summary>
    /// <param name="source">The options of the window.</param>
    /// <remarks>The settings don't change.</remarks>
    public void CopyFrom(MemberListState source)
    {
        SelectedKind = Kinds.Single(kind => kind.Kind == source.SelectedKind.Kind);
        Settings = source.Settings;
    }

    /// <summary>
    ///     Returns the options to their defaults.
    /// </summary>
    /// <remarks>The defaults also replace the options that another window stored in the settings.</remarks>
    [RelayCommand]
    private void Reset()
    {
        _settings.Update(static _ => new MemberListSettings());
        Settings = new MemberListSettings();
    }

    private void Update(Func<MemberListSettings, MemberListSettings> change)
    {
        // The file can contain the other options of another window
        _settings.Update(change);
        Settings = change(Settings);
    }
}

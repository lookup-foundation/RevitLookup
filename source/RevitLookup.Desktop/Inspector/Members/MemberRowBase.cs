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
using RevitLookup.Desktop.Inspector.Rows;

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Represents a row for a member of one object or of several objects.
/// </summary>
/// <param name="step">The step with the list.</param>
/// <param name="declaration">The member without a value.</param>
internal abstract partial class MemberRowBase(MemberListStep step, InspectedMember declaration) : InspectorRow
{
    /// <inheritdoc />
    public override string Name { get; } = declaration.DisplayName;

    /// <summary>
    ///     Gets the identifier of the member among the members of all types.
    /// </summary>
    public MemberKey Key { get; } = declaration.Key;

    /// <summary>
    ///     Gets the member without a value.
    /// </summary>
    public InspectedMember Declaration { get; } = declaration;

    /// <summary>
    ///     Gets or sets a value indicating whether the member is first in the list of each object.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PinCommandName))]
    public partial bool IsPinned { get; set; }

    /// <summary>
    ///     Gets the name of the command that pins or unpins the member.
    /// </summary>
    public string PinCommandName => IsPinned ? "Unpin" : "Pin to Top";

    /// <summary>
    ///     Gets a value indicating whether the member is a parameter of the element, which opens as an object with its own members.
    /// </summary>
    public bool IsParameter => Declaration.Kind is MemberKind.Parameter;

    /// <summary>
    ///     Gets a value indicating whether the list of all members contains the row.
    /// </summary>
    public abstract bool IsInAllMembers { get; }

    /// <summary>
    ///     Gets the declaration in the notation of C#.
    /// </summary>
    public string Signature => Declaration.Signature;

    /// <summary>
    ///     Gets the path from the object to the member.
    /// </summary>
    public string Path => Declaration.Path;

    /// <inheritdoc />
    public override RowNoun Noun => IsParameter ? RowNoun.Parameter : RowNoun.Member;

    /// <inheritdoc />
    protected override IEnumerable<string?> HiddenTexts => [Declaration.Identifier];

    /// <summary>
    ///     Gets a value indicating whether a person can change the value in its row.
    /// </summary>
    public abstract bool CanEdit { get; }

    /// <summary>
    ///     Gets a value indicating whether the window changed the value.
    /// </summary>
    public abstract bool CanRestore { get; }

    /// <summary>
    ///     Shows the field with the value.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public abstract Task EditAsync();

    /// <summary>
    ///     Writes the value that the member had before the first change in the window.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public abstract Task RestoreAsync();

    /// <summary>
    ///     Pins or unpins the member for each object.
    /// </summary>
    [RelayCommand]
    private void TogglePin()
    {
        step.TogglePin(this);
    }
}

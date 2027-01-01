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

using System.ComponentModel;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Represents a list of members in groups, with the kinds that filter it, the pinned members, and the fields that change the values.
/// </summary>
internal abstract class MemberListStep : InspectorStep
{
    private readonly RequestCancellation _commands = new();
    private readonly SettingsFile<GeneralSettings> _generalSettings;
    private readonly MemberListState _memberListState;
    private readonly SettingsFile<PinnedMembers> _pinnedMembers;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberListStep" /> class.
    /// </summary>
    /// <param name="target">The content of the step.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="memberListState">The filter and the order of the members.</param>
    /// <param name="pinnedMembers">The members that are first in the list of each object.</param>
    /// <param name="generalSettings">The settings with the number of digits.</param>
    /// <param name="timeProvider">The clock that measures the delays.</param>
    protected MemberListStep(InspectorTarget target, OpenObjects openObjects, MemberListState memberListState, SettingsFile<PinnedMembers> pinnedMembers, SettingsFile<GeneralSettings> generalSettings, TimeProvider timeProvider) : base(target, openObjects, timeProvider)
    {
        _memberListState = memberListState;
        _pinnedMembers = pinnedMembers;
        _generalSettings = generalSettings;
        RowGroups = new RowGroups(this);
    }

    /// <summary>
    ///     An event that is raised when Revit rejects a change and the step has no place for the reason.
    /// </summary>
    /// <remarks>A person who changes the text again raises the event without a reason.</remarks>
    public event EventHandler<ChangeRejectedEventArgs>? ChangeRejected;

    /// <summary>
    ///     Gets a value indicating whether a person selects the kind of the members.
    /// </summary>
    public bool HasKinds => !Target.HasOnlyParameters;

    /// <summary>
    ///     Gets the format of the numbers that the settings select.
    /// </summary>
    public NumberFormat NumberFormat => new(_generalSettings.Current.DecimalDigitCount);

    /// <inheritdoc />
    public override string SearchPrompt => SelectedKind.SearchPrompt;

    /// <inheritdoc />
    public override string EmptyText => SelectedKind.EmptyText;

    /// <inheritdoc />
    public override bool CanShowAll => base.CanShowAll || HasKinds && _memberListState.SelectedKind != _memberListState.Kinds[0];

    /// <inheritdoc />
    /// <remarks>The list of the kinds shows the number of the members.</remarks>
    public override string CountText => !HasKinds && HasList ? RowCountFormat.Parameter.Format(Members.Count) : string.Empty;

    /// <inheritdoc />
    public override MemberRowBase? EditableMember => SelectedRow is MemberRowBase { CanEdit: true } member ? member : null;

    /// <summary>
    ///     Gets every member, also the ones that the filters hide.
    /// </summary>
    protected abstract IReadOnlyList<MemberRowBase> Members { get; }

    /// <summary>
    ///     Gets the kind of the members in the list.
    /// </summary>
    protected MemberKindFilter SelectedKind => HasKinds ? _memberListState.SelectedKind : MemberKindFilter.OnlyParameters;

    /// <summary>
    ///     Gets the groups, which a person collapses and expands.
    /// </summary>
    protected RowGroups RowGroups { get; }

    /// <summary>
    ///     Gets the token that <see cref="CancelCommands" /> cancels.
    /// </summary>
    protected CancellationToken CommandToken => _commands.Token;

    /// <summary>
    ///     Gets a value indicating whether a person sees the reason under the field of a rejected change.
    /// </summary>
    protected virtual bool HasVisibleReason => State is StepState.Open or StepState.Paused;

    /// <inheritdoc />
    public override void CancelCommands()
    {
        _commands.Restart();
    }

    /// <inheritdoc />
    public override void ShowAll()
    {
        if (HasKinds)
        {
            _memberListState.SelectedKind = _memberListState.Kinds[0];
        }

        base.ShowAll();
    }

    /// <summary>
    ///     Adds a member to the first group of each object or removes it.
    /// </summary>
    /// <param name="member">The member.</param>
    public void TogglePin(MemberRowBase member)
    {
        _pinnedMembers.Update(pinnedMembers => pinnedMembers.Toggle(member));
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        base.Dispose();
        _commands.Dispose();
    }

    /// <summary>
    ///     Returns the members of every kind that the other filters include.
    /// </summary>
    /// <returns>The members in the order of <see cref="Members" />.</returns>
    protected abstract IReadOnlyList<MemberRowBase> GetListedMembers();

    /// <inheritdoc />
    protected override void OnPropertyChanged(PropertyChangedEventArgs eventArgs)
    {
        base.OnPropertyChanged(eventArgs);

        if (eventArgs.PropertyName is nameof(Failure))
        {
            UpdateCounts(GetListedMembers());
        }
    }

    /// <summary>
    ///     Shows the number of the members beside each kind.
    /// </summary>
    /// <param name="members">The result of <see cref="GetListedMembers" />.</param>
    protected void UpdateCounts(IReadOnlyList<MemberRowBase> members)
    {
        if (HasKinds && IsVisible)
        {
            _memberListState.UpdateCounts(HasList ? members : null);
        }
    }

    /// <summary>
    ///     Marks the members that a person pinned.
    /// </summary>
    /// <returns>The members that a person pinned or unpinned after the previous call.</returns>
    protected IReadOnlyList<MemberRowBase> UpdatePins()
    {
        var pinnedMembers = _pinnedMembers.Current.Find(Members).ToHashSet();
        var changedMembers = Members.Where(member => member.IsPinned != pinnedMembers.Contains(member)).ToArray();

        foreach (var member in changedMembers)
        {
            member.IsPinned = !member.IsPinned;
        }

        return changedMembers;
    }

    /// <summary>
    ///     Arranges members into groups.
    /// </summary>
    /// <param name="members">The members.</param>
    /// <typeparam name="TRow">The type of the rows with the members.</typeparam>
    /// <returns>The groups with their names and members. The pinned members are the first group.</returns>
    protected IEnumerable<(string Name, IReadOnlyList<TRow> Members)> CreateGroups<TRow>(IReadOnlyList<TRow> members) where TRow : MemberRowBase
    {
        return new MemberGroupFactory(_memberListState, SelectedKind, _pinnedMembers.Current).CreateGroups(members);
    }

    /// <summary>
    ///     Creates the rows of the members that the search finds.
    /// </summary>
    /// <param name="groups">The groups with all members. The search doesn't change their order.</param>
    /// <typeparam name="TRow">The type of the rows with the members.</typeparam>
    /// <returns>The headers and the members of the groups.</returns>
    protected IEnumerable<InspectorRow> CreateRows<TRow>(IEnumerable<(string Name, IReadOnlyList<TRow> Members)> groups) where TRow : MemberRowBase
    {
        return groups
            .Select(group => group with { Members = SearchText.Length == 0 ? group.Members : [..group.Members.Where(member => member.IsFound(SearchText))] })
            .Where(group => group.Members.Count > 0)
            .SelectMany(group => RowGroups.Create(group.Name, group.Members));
    }

    /// <summary>
    ///     Creates the field that changes a value.
    /// </summary>
    /// <param name="member">The member with the current value.</param>
    /// <param name="text">The text that writes the current value again, or <see langword="null" /> if the objects have different values.</param>
    /// <param name="placeholder">The text of the empty field.</param>
    /// <param name="write">The function that writes the new text to the model.</param>
    /// <returns>The field.</returns>
    protected ValueEditor CreateEditor(InspectedMember member, string? text, string? placeholder, Func<string, CancellationToken, Task> write)
    {
        var editor = new ValueEditor(write) { Name = member.DisplayName, InitialText = text, Options = member.EditedOptions, Placeholder = placeholder };
        editor.ErrorsChanged += OnEditorErrorsChanged;
        editor.Failed += (_, eventArgs) => Fail(eventArgs.Exception);

        return editor;
    }

    /// <summary>
    ///     Replaces the list with the error of a reading.
    /// </summary>
    /// <param name="sender">The reader.</param>
    /// <param name="eventArgs">The data of the event.</param>
    protected void OnReaderFailed(object? sender, RequestFailedEventArgs eventArgs)
    {
        Fail(eventArgs.Exception);
    }

    private void OnEditorErrorsChanged(object? sender, DataErrorsChangedEventArgs eventArgs)
    {
        if (!HasVisibleReason)
        {
            ChangeRejected?.Invoke(this, new ChangeRejectedEventArgs(((ValueEditor)sender!).Error));
        }
    }
}

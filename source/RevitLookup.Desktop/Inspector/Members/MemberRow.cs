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
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Calls;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Represents a member of an object with its value.
/// </summary>
internal sealed partial class MemberRow : MemberRowBase
{
    private readonly MembersStep _step;
    private Task<string?>? _completeText;
    private string? _lastText;
    private string? _originalText;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MemberRow" /> class.
    /// </summary>
    /// <param name="step">The step with the object.</param>
    /// <param name="declaration">The member without a value.</param>
    public MemberRow(MembersStep step, InspectedMember declaration) : base(step, declaration)
    {
        _step = step;
        Member = declaration;
        IsUnread = declaration.State is MemberState.Pending;
    }

    /// <summary>
    ///     Gets the member with its last value.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Content), nameof(IsPending), nameof(CanOpen), nameof(CanEvaluate), nameof(CanEdit))]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand), nameof(EvaluateCommand))]
    public partial InspectedMember Member { get; private set; }

    /// <summary>
    ///     Gets the field that changes the value, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Content), nameof(CanEdit))]
    public partial ValueEditor? Editor { get; private set; }

    /// <summary>
    ///     Gets the value before the last reading if it was different, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RoundedPreviousText))]
    public partial string? PreviousText { get; private set; }

    /// <summary>
    ///     Gets <see cref="PreviousText" /> with the digits that the settings select.
    /// </summary>
    public string? RoundedPreviousText => PreviousText is { } previousText && Member.Value is { } value ? NumberText.RoundPrevious(value, previousText, _step.DecimalDigitCount) : PreviousText;

    /// <summary>
    ///     Gets the member and the command that opens its value.
    /// </summary>
    public MemberContent Content => new(Member, OpenCommand, _step.DecimalDigitCount) { Editor = Editor, IsTransactionRequired = IsTransactionRequired };

    /// <summary>
    ///     Gets a value indicating whether Revit hasn't returned the value.
    /// </summary>
    public bool IsPending => Member.State is MemberState.Pending;

    /// <inheritdoc />
    /// <remarks>The value opens as an object or a collection.</remarks>
    public override bool CanOpen => Member.Value is ObjectValue or ImageValue or CollectionValue { ItemCount: > 0 } || HasValueWithPath;

    /// <inheritdoc />
    /// <remarks>The property <c>Parameters</c> of an element opens its parameters. The list contains only the pinned ones.</remarks>
    public override bool IsInAllMembers => IsPinned || !IsParameter;

    /// <inheritdoc />
    public override bool CanEdit => Editor is null && Member.HasEditedText;

    /// <inheritdoc />
    public override bool CanRestore => _originalText is not null && Member.HasEditedText && Member.EditedText != _originalText;

    /// <summary>
    ///     Gets a value indicating whether the member waits for a person.
    /// </summary>
    public bool CanEvaluate => Member.State is MemberState.Deferred;

    /// <summary>
    ///     Gets a value indicating whether Revit rejected the last evaluation outside a transaction.
    /// </summary>
    public bool IsTransactionRequired { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether a person assigns the arguments of the member.
    /// </summary>
    /// <remarks>A property without a getter has the state <see cref="MemberState.ArgumentsRequired" /> and no parameters.</remarks>
    public bool HasArguments => Declaration is { State: MemberState.ArgumentsRequired, HasParameters: true };

    /// <summary>
    ///     Gets a value indicating whether the member waits for its first arguments.
    /// </summary>
    public bool IsWaitingForArguments => HasArguments && Member.State is MemberState.ArgumentsRequired;

    /// <summary>
    ///     Gets a value indicating whether a person can evaluate the member at any time.
    /// </summary>
    public bool CanRepeat => IsWaitingForArguments && Declaration.Limitation is null || Member.State is MemberState.Deferred or MemberState.Evaluated or MemberState.Failed && Declaration.Kind is MemberKind.Property or MemberKind.Method or MemberKind.Extension;

    /// <summary>
    ///     Gets the arguments and the transaction of the evaluation, or <see langword="null" /> if Revit reads the member itself.
    /// </summary>
    public MemberCall? Call => HasArguments || Declaration.State is MemberState.Deferred || CanEvaluate ? field ??= new MemberCall(_step, this) : null;

    /// <summary>
    ///     Gets a value indicating whether the value is an object that has no identifier and opens by its path.
    /// </summary>
    /// <remarks>A path contains only the members that Revit reads itself.</remarks>
    public bool HasValueWithPath => Declaration.State is MemberState.Pending && Member.Value?.CanOpenByPath is true;

    /// <inheritdoc />
    protected override IEnumerable<string?> ValueTexts => [ValueFormatter.FormatText(Member, _step.DecimalDigitCount)];

    /// <inheritdoc />
    protected override IEnumerable<string?> HiddenTexts => [..base.HiddenTexts, Member.Value?.CompleteText];

    /// <summary>
    ///     Gets the text of the value or the type of the exception, or <see langword="null" /> if the member has neither.
    /// </summary>
    public string? Text => Member.Value?.Text ?? Member.Exception?.Type;

    /// <summary>
    ///     Gets a value indicating whether the list received only the start of the text.
    /// </summary>
    /// <remarks>Revit reads only a member without side effects again. An evaluation returns the complete text.</remarks>
    public bool HasCutText => Declaration.State is MemberState.Pending && Member.Value is TextValue { IsCut: true };

    /// <summary>
    ///     Gets a value indicating whether the row shows the previous quantity until the next reading.
    /// </summary>
    public bool HasOutdatedQuantity => IsUnread && Member.Value?.HasUnits is true;

    /// <summary>
    ///     Selects the identifiers of the objects that members returned.
    /// </summary>
    /// <param name="rows">The members.</param>
    /// <returns>The different identifiers in the order of the members.</returns>
    public static IReadOnlyList<string> GetObjectIds(IReadOnlyList<MemberRow> rows)
    {
        return rows.Select(row => row.Member.Value).Where(value => value is ObjectValue or ImageValue).Select(value => value!.ObjectId!).Distinct().ToArray();
    }

    /// <summary>
    ///     Reads the complete text of the value.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the waiting.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the text, the message of the exception, or <see langword="null" /> if the member has neither.
    /// </returns>
    /// <remarks>Revit reads a cut text again only once for each value.</remarks>
    public async Task<string?> ReadTextAsync(CancellationToken cancellationToken)
    {
        if (!HasCutText)
        {
            return Member.Value?.CompleteText ?? Member.Exception?.Message;
        }

        if (_completeText is null or { IsFaulted: true } or { IsCanceled: true })
        {
            _completeText = _step.ReadTextAsync(this);
        }

        return await _completeText.WaitAsync(cancellationToken) ?? Text;
    }

    /// <summary>
    ///     Shows the member after an evaluation.
    /// </summary>
    /// <param name="member">The member with its value, its exception, or the state <see cref="MemberState.Deferred" /> if Revit requires a transaction.</param>
    /// <returns>The identifier of the replaced value, or <see langword="null" />.</returns>
    public string? ShowEvaluated(InspectedMember member)
    {
        IsTransactionRequired = member.State is MemberState.Deferred;

        return Show(member);
    }

    /// <summary>
    ///     Shows the member after a reading.
    /// </summary>
    /// <param name="member">The member with its value or its exception.</param>
    /// <returns>The identifier of the replaced value, or <see langword="null" />.</returns>
    /// <remarks>A path contains only the name. Revit returns the first member if several members have the same name.</remarks>
    public string? Show(InspectedMember member)
    {
        var isSameMember = member.Key == Key;
        var unusedId = isSameMember ? Member.Value?.ObjectId : member.Value?.ObjectId;
        var previousText = _lastText;

        Member = isSameMember ? member : Declaration with { State = MemberState.Deferred };
        PreviousText = previousText is not null && Text is not null && previousText != Text ? previousText : null;
        _lastText = Text;
        _completeText = null;
        IsUnread = false;

        return unusedId;
    }

    /// <summary>
    ///     Shows the member after a change.
    /// </summary>
    /// <param name="member">The member with the new value.</param>
    /// <param name="previousText">The text that writes the previous value again, or <see langword="null" /> if the value has no such text.</param>
    /// <returns>The identifier of the replaced value, or <see langword="null" />.</returns>
    public string? ShowChange(InspectedMember member, string? previousText)
    {
        _originalText ??= previousText;

        return Show(member);
    }

    /// <summary>
    ///     Shows the field in place of the value until a person completes the change.
    /// </summary>
    /// <param name="editor">The field.</param>
    public void Show(ValueEditor editor)
    {
        Editor = editor;
        editor.Closed += (_, _) => Editor = null;
    }

    /// <inheritdoc />
    public override Task EditAsync()
    {
        return _step.EditAsync(this);
    }

    /// <inheritdoc />
    public override Task RestoreAsync()
    {
        return CanRestore ? _step.WriteAsync(this, _originalText!, previousText: null, CancellationToken.None) : Task.CompletedTask;
    }

    /// <summary>
    ///     Marks the value as unread.
    /// </summary>
    /// <returns>The identifier of the removed value, or <see langword="null" />.</returns>
    /// <remarks>The row shows a value that Revit reads itself until the next reading. The value of an evaluation disappears.</remarks>
    public string? MarkUnread()
    {
        IsUnread = Declaration.State is MemberState.Pending;

        if (IsUnread)
        {
            Member = Member.State is MemberState.Deferred ? Declaration : Member;

            return null;
        }

        var removedId = Member.Value?.ObjectId;
        IsTransactionRequired = false;
        Member = Declaration;
        PreviousText = null;
        _lastText = null;

        return removedId;
    }

    /// <summary>
    ///     Marks a member that a person doesn't want to read.
    /// </summary>
    public void Skip()
    {
        IsUnread = false;

        if (IsPending)
        {
            Member = HasArguments ? Declaration : Declaration with { State = MemberState.Deferred };
        }
    }

    /// <summary>
    ///     Shows that Revit evaluates the member.
    /// </summary>
    /// <returns>The identifier of the removed value, or <see langword="null" />.</returns>
    public string? ShowEvaluation()
    {
        var removedId = Member.Value?.ObjectId;
        IsTransactionRequired = false;
        Member = Declaration with { State = MemberState.Pending };

        return removedId;
    }

    /// <summary>
    ///     Marks a quantity as unread after a change of the units.
    /// </summary>
    /// <remarks>The previous quantity remains visible until the next reading. <see cref="PreviousText" /> compares only texts in the same units.</remarks>
    public void MarkQuantityUnread()
    {
        if (Declaration.State is MemberState.Pending && Member.Value?.HasUnits is true)
        {
            IsUnread = true;
            PreviousText = null;
            _lastText = null;
        }
    }

    /// <summary>
    ///     Shows the numbers with the digits that the settings select.
    /// </summary>
    public void UpdateNumbers()
    {
        OnPropertyChanged(nameof(Content));
        OnPropertyChanged(nameof(RoundedPreviousText));
    }

    /// <summary>
    ///     Selects the member in the list of its object.
    /// </summary>
    public void Find()
    {
        _step.Find(this);
    }

    /// <inheritdoc />
    /// <remarks>If the value of a parameter doesn't open, the parameter itself opens.</remarks>
    public override bool TryOpen(bool isNewWindow)
    {
        if (CanOpen)
        {
            _step.Open(this, isNewWindow);
            return true;
        }

        if (IsParameter)
        {
            OpenParameter(isNewWindow);
            return true;
        }

        return false;
    }

    /// <inheritdoc />
    public override bool TryEvaluate()
    {
        return (CanEvaluate || IsWaitingForArguments) && TryEvaluateAgain(isInTransaction: false);
    }

    /// <inheritdoc />
    public override bool TryEvaluateAgain(bool isInTransaction)
    {
        if (!CanRepeat)
        {
            return false;
        }

        if (isInTransaction)
        {
            EvaluateInTransaction();
        }
        else
        {
            Evaluate();
        }

        return true;
    }

    /// <summary>
    ///     Opens the parameter itself in place of its value.
    /// </summary>
    /// <param name="isNewWindow"><see langword="true" /> to open a new window; otherwise, <see langword="false" />.</param>
    public void OpenParameter(bool isNewWindow)
    {
        _step.OpenParameter(this, isNewWindow);
    }

    /// <summary>
    ///     Evaluates the member in a transaction.
    /// </summary>
    /// <remarks>If the member waits for its first arguments, the fields appear with the selected transaction.</remarks>
    public void EvaluateInTransaction()
    {
        if (IsWaitingForArguments)
        {
            Call!.IsInTransaction = true;
        }

        Evaluate(isInTransaction: true);
    }

    /// <summary>
    ///     Evaluates the member.
    /// </summary>
    /// <remarks>The transaction depends on <see cref="MemberCall.IsInTransaction" />.</remarks>
    [RelayCommand(CanExecute = nameof(CanRepeat))]
    private void Evaluate()
    {
        Evaluate(Call is { IsInTransaction: true });
    }

    private void Evaluate(bool isInTransaction)
    {
        if (IsWaitingForArguments)
        {
            _step.RequestArguments(this);
        }
        else if (Call is null || Call.Validate())
        {
            _ = _step.EvaluateAsync(this, isInTransaction);
        }
        else
        {
            _step.RequestDetails();
        }
    }
}

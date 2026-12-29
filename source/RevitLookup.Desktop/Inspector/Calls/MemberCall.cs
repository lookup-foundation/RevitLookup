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
using RevitLookup.Desktop.Inspector.Members;

namespace RevitLookup.Desktop.Inspector.Calls;

/// <summary>
///     Represents the call of a member that a person starts.
/// </summary>
/// <param name="step">The step with the open object.</param>
/// <param name="member">The member.</param>
/// <remarks>The row of the member preserves the texts while a person selects other rows.</remarks>
internal sealed partial class MemberCall(MembersStep step, MemberRow member) : ObservableObject
{
    /// <summary>
    ///     Gets the fields in the order of the parameters.
    /// </summary>
    public IReadOnlyList<ArgumentInput> Arguments { get; } = member.HasArguments ? CreateArguments(step, member.Declaration.Parameters!) : [];

    /// <summary>
    ///     Gets the reason why a person can't call the member, or <see langword="null" />.
    /// </summary>
    public string? Limitation { get; } = member.Declaration.Limitation;

    /// <summary>
    ///     Gets a value indicating whether a person can call the member.
    /// </summary>
    public bool IsSupported => Limitation is null;

    /// <summary>
    ///     Gets the field that receives the focus, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial ArgumentInput? RequestedArgument { get; private set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the member runs in a transaction.
    /// </summary>
    /// <remarks>Revit rejects a change of the model outside a transaction.</remarks>
    [ObservableProperty]
    public partial bool IsInTransaction { get; set; }

    /// <summary>
    ///     Moves the focus to the first field.
    /// </summary>
    public void RequestArguments()
    {
        RequestedArgument = Arguments[0];
    }

    /// <summary>
    ///     Marks the request of the focus as complete.
    /// </summary>
    public void CompleteRequest()
    {
        RequestedArgument = null;
    }

    /// <summary>
    ///     Validates the texts and moves the focus to the first wrong one.
    /// </summary>
    /// <returns><see langword="true" /> if the call accepts all texts; otherwise, <see langword="false" />.</returns>
    public bool Validate()
    {
        var wrongArguments = Arguments.Where(argument => !argument.Validate()).ToArray();
        RequestedArgument = wrongArguments.FirstOrDefault();

        return wrongArguments.Length == 0;
    }

    /// <summary>
    ///     Shows below a field that Revit has no object for its text.
    /// </summary>
    /// <param name="missingText">The text of the argument that Revit rejected.</param>
    /// <returns><see langword="true" /> if a field contains the text; otherwise, <see langword="false" />.</returns>
    public bool TryReject(string missingText)
    {
        var rejectedArgument = Arguments.FirstOrDefault(argument => argument.TryReject(missingText));
        RequestedArgument = rejectedArgument;

        return rejectedArgument is not null;
    }

    /// <summary>
    ///     Offers the open documents in the fields of the type <c>Document</c>.
    /// </summary>
    public void UpdateDocuments()
    {
        foreach (var argument in Arguments)
        {
            step.ShowDocuments(argument);
        }
    }

    /// <summary>
    ///     Copies the texts and the transaction of another call.
    /// </summary>
    /// <param name="call">The call with the same number of parameters.</param>
    public void CopyFrom(MemberCall call)
    {
        foreach (var (argument, otherArgument) in Arguments.Zip(call.Arguments))
        {
            argument.Text = otherArgument.Text;
        }

        IsInTransaction = call.IsInTransaction;
    }

    /// <summary>
    ///     Moves the focus to the row of the member.
    /// </summary>
    public void ReturnToRow()
    {
        step.Find(member);
    }

    /// <summary>
    ///     Calls the member with the arguments.
    /// </summary>
    /// <remarks>The command remains available during a call, because a disabled button loses the focus.</remarks>
    [RelayCommand(AllowConcurrentExecutions = true, CanExecute = nameof(IsSupported))]
    private async Task EvaluateAsync()
    {
        if (Validate())
        {
            await step.EvaluateAsync(member, IsInTransaction);
        }
    }

    private static ArgumentInput[] CreateArguments(MembersStep step, IReadOnlyList<MemberParameter> parameters)
    {
        ArgumentInput[] arguments = [..parameters.Select(ArgumentInput.Create)];
        Array.ForEach(arguments, step.ShowDocuments);

        return arguments;
    }
}

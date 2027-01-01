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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Selection;
using RevitLookup.Desktop.CommandLine;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Objects;

/// <summary>
///     Runs the commands of a person on objects of Revit.
/// </summary>
/// <param name="runner">The runner that shows the error of a command.</param>
/// <param name="requests">The requests that wait for the end of a dialog or a command in Revit.</param>
/// <param name="inspection">The contract that runs the commands of an object.</param>
/// <param name="editing">The contract that deletes elements.</param>
/// <param name="selection">The contract that changes the selection in Revit.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="deletionDialog">The dialog before the deletion of elements.</param>
/// <param name="terminalProgram">The program of the copied commands.</param>
/// <remarks>A command for the selected rows takes the function that describes them, because this request can fail with the same message.</remarks>
internal sealed class ObjectCommands([FromKeyedServices] RequestRunner runner, [FromKeyedServices] RevitRequests requests, IInspection inspection, IEditing editing, ISelection selection, OpenObjects openObjects, IDeletionDialog deletionDialog, TerminalProgram terminalProgram)
{
    private readonly CopyOperation _copying = new();

    /// <summary>
    ///     An event that is raised when <see cref="IsWaiting" /> changes.
    /// </summary>
    public event EventHandler? IsWaitingChanged
    {
        add => requests.IsWaitingChanged += value;
        remove => requests.IsWaitingChanged -= value;
    }

    /// <summary>
    ///     Gets the runner with the message about the last failed command.
    /// </summary>
    public RequestRunner Runner => runner;

    /// <summary>
    ///     Gets a value indicating whether a command waits for the end of a dialog or another command in Revit.
    /// </summary>
    public bool IsWaiting => requests.IsWaiting;

    /// <summary>
    ///     Runs a command of an object.
    /// </summary>
    /// <param name="targetedAction">The command and its object.</param>
    /// <param name="open">The action that opens the returned objects. A command without a result doesn't call it.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous run.
    ///     The task result is <see langword="false" /> if the request failed; otherwise, <see langword="true" />.
    /// </returns>
    /// <remarks>The action retains the objects, because the method releases them after the call.</remarks>
    public Task<bool> RunActionAsync(TargetedAction targetedAction, Action<IReadOnlyList<string>> open, CancellationToken cancellationToken)
    {
        return runner.RunAsync(async token =>
        {
            var request = new RunActionRequest { ObjectId = targetedAction.ObjectId, ActionId = targetedAction.Action.Id };
            var result = await requests.SendAsync(requestToken => inspection.RunActionAsync(request, requestToken), token);
            openObjects.Receive(result.ObjectIds, token);

            if (result.ObjectIds.Count > 0)
            {
                open.Invoke(result.ObjectIds);
                openObjects.Release(result.ObjectIds);
            }
        }, cancellationToken, exception => exception.GetPartMessage(targetedAction.Action.Name));
    }

    /// <summary>
    ///     Selects the elements and the geometry of the selected rows in Revit.
    /// </summary>
    /// <param name="describe">The function that describes the objects of the rows.</param>
    /// <param name="prepare">The action that receives the objects before the request.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous selection.</returns>
    /// <remarks>If Revit can select none of the objects, its selection is unchanged.</remarks>
    public Task SelectAsync(Func<Task<IReadOnlyList<InspectedObject>>> describe, Action<IReadOnlyList<InspectedObject>> prepare, CancellationToken cancellationToken)
    {
        return SendSelectionAsync(describe, prepare, (objectIds, token) => selection.SelectAsync(new SelectObjectsRequest { ObjectIds = objectIds }, token), cancellationToken);
    }

    /// <summary>
    ///     Selects the elements and the geometry of the selected rows and moves the active view of Revit to them.
    /// </summary>
    /// <param name="describe">The function that describes the objects of the rows.</param>
    /// <param name="prepare">The action that receives the objects before the request.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>If Revit can show none of the objects, its view is unchanged.</remarks>
    public Task ShowAsync(Func<Task<IReadOnlyList<InspectedObject>>> describe, Action<IReadOnlyList<InspectedObject>> prepare, CancellationToken cancellationToken)
    {
        return SendSelectionAsync(describe, prepare, (objectIds, token) => selection.ShowAsync(new ShowObjectsRequest { ObjectIds = objectIds }, token), cancellationToken);
    }

    /// <summary>
    ///     Asks a person and deletes the elements of the selected rows in one transaction.
    /// </summary>
    /// <param name="describe">The function that describes the objects of the rows. The method ignores the objects that Revit can't delete.</param>
    /// <param name="follow">The function that receives the running deletion and waits for its end.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous deletion.</returns>
    /// <remarks>If Revit rejects the deletion of one element, the model has all of them.</remarks>
    public Task DeleteAsync(Func<Task<IReadOnlyList<InspectedObject>>> describe, Func<Task, Task> follow, CancellationToken cancellationToken)
    {
        runner.CloseError();

        return runner.RunAsync(async token =>
        {
            InspectedObject[] elements = [..(await describe.Invoke()).Where(static inspectedObject => inspectedObject.IsDeletable).DistinctBy(static inspectedObject => inspectedObject.Element)];

            if (elements.Length == 0 || !await deletionDialog.ConfirmAsync(elements))
            {
                return;
            }

            var request = new DeleteElementsRequest { ObjectIds = GetObjectIds(elements) };
            var deletion = requests.SendAsync(requestToken => editing.DeleteAsync(request, requestToken), token);

            await follow.Invoke(deletion);
        }, cancellationToken);
    }

    /// <summary>
    ///     Creates a text for the clipboard.
    /// </summary>
    /// <param name="format">The format, or <see langword="null" /> for the one of the key Ctrl+C.</param>
    /// <param name="createText">The function that creates the text.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the text, or <see langword="null" /> if a person canceled the operation or a request failed.
    /// </returns>
    public async Task<string?> CreateCopyTextAsync(CopyFormat? format, Func<CancellationToken, Task<string>> createText)
    {
        string? text = null;
        await runner.RunAsync(async _ => text = await _copying.RunAsync(createText), CancellationToken.None);

        return format is CopyFormat.Command && text is { Length: > 0 } ? terminalProgram.CompleteCommand(text) : text;
    }

    /// <summary>
    ///     Attempts to cancel the copying.
    /// </summary>
    /// <returns><see langword="true" /> if a copying was active; otherwise, <see langword="false" />.</returns>
    public bool TryCancelCopying()
    {
        return _copying.TryCancel();
    }

    private Task SendSelectionAsync(Func<Task<IReadOnlyList<InspectedObject>>> describe, Action<IReadOnlyList<InspectedObject>> prepare, Func<IReadOnlyList<string>, CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        return runner.RunAsync(async token =>
        {
            InspectedObject[] objects = [..(await describe.Invoke()).Where(static inspectedObject => inspectedObject.IsSelectable)];

            if (objects.Length > 0)
            {
                prepare.Invoke(objects);
                await requests.SendAsync(requestToken => send.Invoke(GetObjectIds(objects), requestToken), token);
            }
        }, cancellationToken, static exception => exception.SelectionMessage);
    }

    private static IReadOnlyList<string> GetObjectIds(InspectedObject[] objects)
    {
        return Array.ConvertAll(objects, static inspectedObject => inspectedObject.ObjectId);
    }
}

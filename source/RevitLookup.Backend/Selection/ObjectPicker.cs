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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Selection;

namespace RevitLookup.Backend.Selection;

/// <summary>
///     Represents the picks of a person in the active view.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="revitThread">The thread that runs the picks.</param>
/// <param name="selection">The selection in the window of Revit.</param>
internal sealed class ObjectPicker<TDocument>(IRevitThread revitThread, IRevitSelection<TDocument> selection) where TDocument : class
{
    /// <summary>
    ///     Waits until the person picks an object in the active view.
    /// </summary>
    /// <param name="kind">The kind of the object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to end the pick.</param>
    /// <returns>
    ///     A task that represents the asynchronous pick.
    ///     The task result contains the picked object with its path, or <see langword="null" /> if the person canceled the pick.
    /// </returns>
    /// <remarks>
    ///     Any thread can call the method.
    ///     The pick runs outside <see cref="RevitQueue" />, which reports the pick as an active command to the other requests.
    ///     The cancellation completes the task immediately. Revit ends the pick when it processes the message of the Esc key.
    /// </remarks>
    public async Task<InspectedSource<TDocument>?> PickAsync(PickKind kind, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var completion = new TaskCompletionSource<InspectedSource<TDocument>?>(TaskCreationOptions.RunContinuationsAsynchronously);

        if (!revitThread.TryPostInteraction(() => Pick(kind, completion, cancellationToken)))
        {
            throw new InvalidOperationException("Revit rejected the external event of the pick.");
        }

        return await completion.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private void Pick(PickKind kind, TaskCompletionSource<InspectedSource<TDocument>?> completion, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        try
        {
            using (cancellationToken.Register(revitThread.CancelInteraction))
            {
                var picked = selection.Pick(kind);

                // The Esc key can end the pick before the cancellation of the task
                if (!cancellationToken.IsCancellationRequested)
                {
                    completion.SetResult(picked);
                }
            }
        }
        catch (Exception exception)
        {
            completion.SetException(exception);
        }
    }
}

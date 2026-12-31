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

using RevitLookup.Contracts.Errors;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Represents the requests of one view model to Revit.
/// </summary>
/// <remarks>Revit processes a request only between its own commands, therefore a request waits while a dialog is open or a command is active.</remarks>
internal sealed class RevitRequests : IDisposable
{
    private readonly RevitSession _session;
    private readonly SynchronizationContext _synchronizationContext;
    private TaskCompletionSource _availability = new();
    private int _pendingCount;
    private int _timedOutCount;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitRequests" /> class.
    /// </summary>
    /// <param name="session">The session with the state of Revit.</param>
    /// <param name="synchronizationContext">The user interface thread.</param>
    public RevitRequests(RevitSession session, SynchronizationContext synchronizationContext)
    {
        _session = session;
        _synchronizationContext = synchronizationContext;
        session.StateChanged += OnSessionStateChanged;
    }

    /// <summary>
    ///     An event that is raised when <see cref="IsWaiting" /> changes.
    /// </summary>
    public event EventHandler? IsWaitingChanged;

    /// <summary>
    ///     Gets a value indicating whether a request waits for the end of a dialog or a command in Revit.
    /// </summary>
    public bool IsWaiting { get; private set; }

    /// <summary>
    ///     Sends a request and repeats it after a timeout.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="send">The function that sends the request.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the response of Revit.
    /// </returns>
    /// <remarks>After a timeout the next attempt starts when the dialog closes or the command ends. A request that fails after its cancellation is a canceled request.</remarks>
    public async Task<TResult> SendAsync<TResult>(Func<CancellationToken, Task<TResult>> send, CancellationToken cancellationToken)
    {
        var hasTimedOut = false;
        _pendingCount++;
        UpdateIsWaiting();

        try
        {
            while (true)
            {
                try
                {
                    return await send(cancellationToken);
                }
                catch (Exception exception) when (cancellationToken.IsCancellationRequested && exception is not OperationCanceledException)
                {
                    throw new OperationCanceledException(exception.Message, exception, cancellationToken);
                }
                catch (RemoteRpcException exception) when (exception.DeserializedErrorData is RequestTimeoutError)
                {
                    if (!hasTimedOut)
                    {
                        hasTimedOut = true;
                        _timedOutCount++;
                        UpdateIsWaiting();
                    }

                    await WaitForRevitAsync(cancellationToken);
                }
            }
        }
        finally
        {
            _pendingCount--;
            _timedOutCount -= hasTimedOut ? 1 : 0;
            UpdateIsWaiting();
        }
    }

    /// <summary>
    ///     Sends a request without a result and repeats it after a timeout.
    /// </summary>
    /// <param name="send">The function that sends the request.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous request.</returns>
    public Task SendAsync(Func<CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        return SendAsync(async token =>
        {
            await send(token);

            return true;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _session.StateChanged -= OnSessionStateChanged;
    }

    private Task WaitForRevitAsync(CancellationToken cancellationToken)
    {
        return _session.State.WaitReason is null ? Task.CompletedTask : _availability.Task.WaitAsync(cancellationToken);
    }

    private void OnSessionStateChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => UpdateAvailability(), null);
    }

    private void UpdateAvailability()
    {
        if (_session.State.WaitReason is null)
        {
            var availability = _availability;
            _availability = new TaskCompletionSource();
            availability.SetResult();
        }

        UpdateIsWaiting();
    }

    private void UpdateIsWaiting()
    {
        var isWaiting = _pendingCount > 0 && (_timedOutCount > 0 || _session.State.WaitReason is not null);

        if (isWaiting != IsWaiting)
        {
            IsWaiting = isWaiting;
            IsWaitingChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}

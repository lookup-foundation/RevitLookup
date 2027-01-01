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

using System.Diagnostics;
using Avalonia.Threading;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Playground.Revit.Model;
using StreamJsonRpc;
using StreamJsonRpc.Protocol;

namespace RevitLookup.Desktop.Testing.Requests;

/// <summary>
///     Sends requests to an emulated Revit without a connection between the processes.
/// </summary>
/// <param name="addin">The emulated Revit.</param>
/// <param name="timeProvider">The clock of the requests.</param>
internal sealed class DirectRequests(EmulatedAddin addin, TimeProvider timeProvider)
{
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(30);

    private readonly AsyncSemaphore _turn = new(1);

    private int _count;

    /// <summary>
    ///     Gets or sets the requests of the current test, or <see langword="null" /> if its window has a connection.
    /// </summary>
    public static DirectRequests? Current { get; set; }

    /// <summary>
    ///     Gets or sets the time that Revit requires for each request.
    /// </summary>
    /// <remarks>The delay of the emulated Revit applies once to all waiting requests.</remarks>
    public TimeSpan Duration { get; set; }

    /// <summary>
    ///     Sends a request.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="send">The function that calls the emulated contract.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="requiresRevit"><see langword="true" /> to wait for the previous requests and <see cref="Duration" />; <see langword="false" /> if the add-in responds without a call of the Revit API.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the response.
    /// </returns>
    /// <remarks>The caller continues before the request starts, as after a request to another process.</remarks>
    public async Task<TResult> SendAsync<TResult>(Func<Task<TResult>> send, CancellationToken cancellationToken, bool requiresRevit = true)
    {
        await Task.Yield();

        if (Duration == TimeSpan.Zero || !requiresRevit)
        {
            return await SendNowAsync(send);
        }

        using var turn = await _turn.EnterAsync(cancellationToken);
        await Task.Delay(Duration, timeProvider, cancellationToken);

        return await SendNowAsync(send);
    }

    /// <summary>
    ///     Advances the clock between the arrival of a response and the code that waits for it.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="request">The request.</param>
    /// <param name="blockedTime">The time during which the user interface thread is blocked, or <see cref="TimeSpan.Zero" />.</param>
    /// <returns>The task that the thread of the connection completes.</returns>
    public Task<TResult> ReceiveWhileBlockedAsync<TResult>(Task<TResult> request, TimeSpan blockedTime)
    {
        if (blockedTime == TimeSpan.Zero)
        {
            return request;
        }

        var response = new TaskCompletionSource<TResult>();
        _ = CompleteAsync();

        return response.Task;

        async Task CompleteAsync()
        {
            await ((Task)request).ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);

            // The user interface thread can run the function of Task.Run itself while it waits
            var connection = new Thread(() => response.SetFromTask(request));
            connection.Start();
            connection.Join();
            ((FakeTimeProvider)timeProvider).Advance(blockedTime);
        }
    }

    /// <summary>
    ///     Gets the time of a member by the clock of the test.
    /// </summary>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The time.</returns>
    public TimeSpan GetDuration(string memberName)
    {
        return addin.Revit.Settings.MemberDelay.GetNext(memberName);
    }

    /// <summary>
    ///     Receives the responses for which Revit requires no further time.
    /// </summary>
    /// <exception cref="TimeoutException">Revit didn't respond.</exception>
    public void Receive()
    {
        var startTimestamp = Stopwatch.GetTimestamp();
        Dispatcher.UIThread.RunJobs();

        while (!addin.IsWaiting(_count))
        {
            if (Stopwatch.GetElapsedTime(startTimestamp) > TimeLimit)
            {
                throw CreateTimeoutException();
            }

            Thread.Yield();
            Dispatcher.UIThread.RunJobs();
        }
    }

    private TimeoutException CreateTimeoutException()
    {
        return new TimeoutException($"{_count} requests have no response.");
    }

    /// <summary>
    ///     Creates the exception that the client of a connection receives.
    /// </summary>
    private static RemoteInvocationException CreateRemoteException(Exception exception)
    {
        if (exception is ContractException rejection)
        {
            return new RemoteInvocationException(rejection.Message, rejection.ErrorCode, rejection.ErrorData, rejection.Error);
        }

        var errorData = new CommonErrorData(exception);

        return new RemoteInvocationException(exception.Message, (int)JsonRpcErrorCode.InvocationError, errorData, errorData);
    }

    private async Task<TResult> SendNowAsync<TResult>(Func<Task<TResult>> send)
    {
        WaitForRunningRequests();
        _count++;

        try
        {
            return await send();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw CreateRemoteException(exception);
        }
        finally
        {
            _count--;
        }
    }

    private void WaitForRunningRequests()
    {
        // A new request joins the running ones, and the delay of the emulated Revit doesn't apply to it
        if (!SpinWait.SpinUntil(() => addin.IsWaiting(requestCount: 0), TimeLimit))
        {
            throw CreateTimeoutException();
        }
    }
}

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
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Backend.Threading;

/// <summary>
///     Represents the queue of the requests that call the Revit API.
/// </summary>
/// <remarks>
///     <para>A request consists of steps. The Revit thread runs the steps in portions, and Revit processes the input of the person between two portions.</para>
///     <para>The requests run in the order of their arrival. The objects that a person selects in Revit open before the waiting requests, because the window cancels these requests.</para>
/// </remarks>
internal sealed class RevitQueue : IDisposable
{
    /// <summary>
    ///     The time of a portion.
    /// </summary>
    /// <remarks>
    ///     The value follows <see href="https://web.dev/articles/rail">RAIL</see>: a response to input within 100 ms requires that other work takes at most 50 ms.
    /// </remarks>
    private static readonly TimeSpan PortionTime = TimeSpan.FromMilliseconds(50);

    /// <summary>
    ///     The wait after which the queue names the reason, and the interval between two checks of it.
    /// </summary>
    /// <remarks>
    ///     The value follows <see href="https://www.nngroup.com/articles/response-times-3-important-limits/">Response Times: The 3 Important Limits</see>: a delay of more than one second interrupts the thought of a person.
    /// </remarks>
    private static readonly TimeSpan WaitNoticeTime = TimeSpan.FromSeconds(1);

    /// <summary>
    ///     The time that Revit has to start the next portion of a request.
    /// </summary>
    /// <remarks>
    ///     The <see href="https://github.com/modelcontextprotocol/typescript-sdk/blob/1.32.3/src/shared/protocol.ts">SDK of the Model Context Protocol</see> ends a request after 60 seconds (<c>DEFAULT_REQUEST_TIMEOUT_MSEC</c>).
    ///     The client receives the reason for the wait before its own limit.
    /// </remarks>
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(30);

    private readonly Lock _lock = new();
    private readonly List<RevitRequest> _requests = [];
    private readonly IRevitThread _revitThread;
    private readonly TimeProvider _timeProvider;
    private readonly ITimer _waitTimer;

    private bool _isDisposed;
    private bool _isPortionPosted;
    private bool _isPortionRunning;
    private bool _isWaitTimerActive;
    private long _lastPortionEnd;
    private int _portionNumber;
    private WaitReason? _waitReason;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitQueue" /> class.
    /// </summary>
    /// <param name="revitThread">The thread that runs the portions.</param>
    /// <param name="timeProvider">The clock of the portions and the waits.</param>
    public RevitQueue(IRevitThread revitThread, TimeProvider timeProvider)
    {
        _revitThread = revitThread;
        _timeProvider = timeProvider;
        _lastPortionEnd = timeProvider.GetTimestamp();
        _waitTimer = timeProvider.CreateTimer(_ => CheckWait(), state: null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>
    ///     An event that is raised when <see cref="WaitReason" /> changes.
    /// </summary>
    /// <remarks>The Revit thread or the thread pool raises the event.</remarks>
    public event EventHandler? WaitReasonChanged;

    /// <summary>
    ///     Gets the reason for the wait of the requests, or <see langword="null" /> if Revit runs them.
    /// </summary>
    public WaitReason? WaitReason
    {
        get
        {
            lock (_lock)
            {
                return _waitReason;
            }
        }
    }

    /// <summary>
    ///     Gets the number of the requests without a result.
    /// </summary>
    public int RequestCount
    {
        get
        {
            lock (_lock)
            {
                return _requests.Count;
            }
        }
    }

    /// <summary>
    ///     Runs a request on the Revit thread.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="steps">The steps of the request. A step without a result returns <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to remove the remaining steps from the queue.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the first result of a step.
    /// </returns>
    /// <exception cref="ContractException">Revit didn't start the next portion within its time limit.</exception>
    /// <exception cref="ObjectDisposedException">The queue is disposed.</exception>
    /// <remarks>The order of the calls determines the order of the requests.</remarks>
    public Task<TResult> RunAsync<TResult>(IEnumerable<TResult?> steps, CancellationToken cancellationToken) where TResult : class
    {
        return RunAsync(steps, isFirst: false, cancellationToken);
    }

    /// <summary>
    ///     Runs a request on the Revit thread before the waiting ones.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="steps">The steps of the request. A step without a result returns <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to remove the remaining steps from the queue.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the first result of a step.
    /// </returns>
    /// <exception cref="ContractException">Revit didn't start the next portion within its time limit.</exception>
    /// <exception cref="ObjectDisposedException">The queue is disposed.</exception>
    /// <remarks>A request that ran a part of its steps continues after this one.</remarks>
    public Task<TResult> RunFirstAsync<TResult>(IEnumerable<TResult?> steps, CancellationToken cancellationToken) where TResult : class
    {
        return RunAsync(steps, isFirst: true, cancellationToken);
    }

    /// <summary>
    ///     Runs a request with one step on the Revit thread.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="step">The function that returns the result.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to remove the step from the queue.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the result of the step.
    /// </returns>
    /// <exception cref="ContractException">Revit didn't start the step within its time limit.</exception>
    /// <exception cref="ObjectDisposedException">The queue is disposed.</exception>
    public Task<TResult> RunAsync<TResult>(Func<TResult> step, CancellationToken cancellationToken) where TResult : class
    {
        return RunAsync(GetSteps(), cancellationToken);

        IEnumerable<TResult> GetSteps()
        {
            yield return step.Invoke();
        }
    }

    /// <inheritdoc />
    /// <remarks>The queue cancels the waiting requests.</remarks>
    public void Dispose()
    {
        List<RevitRequest> canceledRequests;

        lock (_lock)
        {
            _isDisposed = true;
            canceledRequests = [.._requests];
            _requests.Clear();
        }

        _waitTimer.Dispose();

        foreach (var request in canceledRequests)
        {
            request.Cancel(new CancellationToken(canceled: true));
        }
    }

    private async Task<TResult> RunAsync<TResult>(IEnumerable<TResult?> steps, bool isFirst, CancellationToken cancellationToken) where TResult : class
    {
        cancellationToken.ThrowIfCancellationRequested();

        var request = new RevitRequest<TResult>(steps, _timeProvider.GetTimestamp());

        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            _requests.Insert(isFirst ? 0 : _requests.Count, request);
            UpdateWaitTimer();
        }

        PostPortion();

        using (cancellationToken.Register(() => Cancel(request, cancellationToken)))
        {
            return await request.Completion.ConfigureAwait(false);
        }
    }

    private void Cancel(RevitRequest request, CancellationToken cancellationToken)
    {
        Remove(request);
        request.Cancel(cancellationToken);
    }

    private void Remove(RevitRequest request)
    {
        lock (_lock)
        {
            _requests.Remove(request);
            UpdateWaitTimer();
        }
    }

    private void PostPortion()
    {
        lock (_lock)
        {
            if (_isPortionPosted || _isPortionRunning || !IsWaiting())
            {
                return;
            }

            _isPortionPosted = true;
        }

        if (!_revitThread.TryPost(RunPortion))
        {
            lock (_lock)
            {
                _isPortionPosted = false;
            }
        }
    }

    private void RunPortion()
    {
        BeginPortion();

        var portionStart = _timeProvider.GetTimestamp();
        var stepStart = portionStart;
        var longestStep = TimeSpan.Zero;

        while (FindNextRequest() is { } request)
        {
            if (request.RunStep())
            {
                Remove(request);
            }

            var stepEnd = _timeProvider.GetTimestamp();
            var stepTime = _timeProvider.GetElapsedTime(stepStart, stepEnd);
            longestStep = stepTime > longestStep ? stepTime : longestStep;
            stepStart = stepEnd;

            if (_timeProvider.GetElapsedTime(portionStart, stepEnd) + longestStep > PortionTime)
            {
                break;
            }
        }

        EndPortion();
    }

    private void BeginPortion()
    {
        bool isWaitOver;

        lock (_lock)
        {
            _isPortionPosted = false;
            _isPortionRunning = true;
            _portionNumber++;

            isWaitOver = _waitReason is not null;
            _waitReason = null;
        }

        if (isWaitOver)
        {
            WaitReasonChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void EndPortion()
    {
        lock (_lock)
        {
            _isPortionRunning = false;
            _lastPortionEnd = _timeProvider.GetTimestamp();
            UpdateWaitTimer();
        }

        PostPortion();
    }

    private RevitRequest? FindNextRequest()
    {
        lock (_lock)
        {
            return _requests.Count > 0 ? _requests[0] : null;
        }
    }

    private void CheckWait()
    {
        int portionNumber;

        lock (_lock)
        {
            if (_isPortionRunning || (_waitReason is null && !_requests.Exists(request => GetWait(request) >= WaitNoticeTime)))
            {
                return;
            }

            portionNumber = _portionNumber;
        }

        PostPortion();

        var waitReason = _revitThread.GetWaitReason();
        bool isReasonChanged;
        List<RevitRequest> expiredRequests;

        lock (_lock)
        {
            if (_portionNumber != portionNumber)
            {
                return;
            }

            isReasonChanged = _waitReason != waitReason;
            _waitReason = waitReason;

            expiredRequests = _requests.FindAll(request => GetWait(request) >= StartTimeout);
            _requests.RemoveAll(expiredRequests.Contains);
        }

        if (isReasonChanged)
        {
            WaitReasonChanged?.Invoke(this, EventArgs.Empty);
        }

        foreach (var request in expiredRequests)
        {
            request.Fail(new ContractException(new RequestTimeoutError { WaitReason = waitReason }));
        }
    }

    private TimeSpan GetWait(RevitRequest request)
    {
        return _timeProvider.GetElapsedTime(Math.Max(request.ArrivalTime, _lastPortionEnd));
    }

    private bool IsWaiting()
    {
        return _requests.Count > 0 || _waitReason is not null;
    }

    private void UpdateWaitTimer()
    {
        var isWaiting = IsWaiting();

        if (isWaiting == _isWaitTimerActive || _isDisposed)
        {
            return;
        }

        _isWaitTimerActive = isWaiting;
        var interval = isWaiting ? WaitNoticeTime : Timeout.InfiniteTimeSpan;
        _waitTimer.Change(interval, interval);
    }
}

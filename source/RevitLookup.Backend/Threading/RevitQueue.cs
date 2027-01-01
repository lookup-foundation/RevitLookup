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
///     <para>A request consists of steps. The Revit thread runs the steps in time slices, and Revit processes the input of the person between two time slices.</para>
///     <para>The requests run in the order of their arrival. The objects that a person selects in Revit open before the waiting requests, because the window cancels these requests.</para>
///     <para>A canceled request remains in the queue until the next time slice, which ends its steps on the Revit thread.</para>
/// </remarks>
public sealed class RevitQueue : IDisposable
{
    /// <summary>
    ///     The wait after which the queue names the reason, and the interval between two checks of it.
    /// </summary>
    /// <remarks>
    ///     The value follows <see href="https://www.nngroup.com/articles/response-times-3-important-limits/">Response Times: The 3 Important Limits</see>: a delay of more than one second interrupts the thought of a person.
    /// </remarks>
    public static readonly TimeSpan WaitNoticeTime = TimeSpan.FromSeconds(1);

    /// <summary>
    ///     The duration of a time slice.
    /// </summary>
    /// <remarks>
    ///     The value follows <see href="https://web.dev/articles/rail">RAIL</see>: a response to input within 100 ms requires that other work takes at most 50 ms.
    /// </remarks>
    private static readonly TimeSpan TimeSlice = TimeSpan.FromMilliseconds(50);

    /// <summary>
    ///     The time that Revit has to start the next time slice of a request.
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
    private bool _isTimeSlicePosted;
    private bool _isTimeSliceRunning;
    private bool _isWaitTimerActive;
    private long _lastTimeSliceEnd;
    private RevitRequest? _runningRequest;
    private int _timeSliceNumber;
    private WaitReason? _waitReason;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitQueue" /> class.
    /// </summary>
    /// <param name="revitThread">The thread that runs the time slices.</param>
    /// <param name="timeProvider">The clock of the time slices and the waits.</param>
    public RevitQueue(IRevitThread revitThread, TimeProvider timeProvider)
    {
        _revitThread = revitThread;
        _timeProvider = timeProvider;
        _lastTimeSliceEnd = timeProvider.GetTimestamp();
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
                return _requests.Count(static request => !request.IsCompleted);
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
    /// <exception cref="ContractException">Revit didn't start the next time slice within its time limit.</exception>
    /// <exception cref="ObjectDisposedException">The queue is disposed.</exception>
    /// <remarks>The order of the calls determines the order of the requests.</remarks>
    public Task<TResult> RunAsync<TResult>(IEnumerable<TResult?> steps, CancellationToken cancellationToken) where TResult : class
    {
        return RunAsync(steps, isFirst: false, isScript: false, cancellationToken);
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
    /// <exception cref="ContractException">Revit didn't start the next time slice within its time limit.</exception>
    /// <exception cref="ObjectDisposedException">The queue is disposed.</exception>
    /// <remarks>A request that ran a part of its steps continues after this one.</remarks>
    public Task<TResult> RunFirstAsync<TResult>(IEnumerable<TResult?> steps, CancellationToken cancellationToken) where TResult : class
    {
        return RunAsync(steps, isFirst: true, isScript: false, cancellationToken);
    }

    /// <summary>
    ///     Runs a script on the Revit thread.
    /// </summary>
    /// <typeparam name="TResult">The type of the result.</typeparam>
    /// <param name="steps">The steps of the script. A step without a result returns <see langword="null" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to remove the remaining steps from the queue.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the first result of a step.
    /// </returns>
    /// <exception cref="ContractException">Revit didn't start the script within its time limit.</exception>
    /// <exception cref="ObjectDisposedException">The queue is disposed.</exception>
    /// <remarks>The author of a script determines the time of its steps. The other requests wait with the reason <see cref="Contracts.Sessions.WaitReason.ScriptActive" /> and have their time limit during a step.</remarks>
    public Task<TResult> RunScriptAsync<TResult>(IEnumerable<TResult?> steps, CancellationToken cancellationToken) where TResult : class
    {
        return RunAsync(steps, isFirst: false, isScript: true, cancellationToken);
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
        lock (_lock)
        {
            _isDisposed = true;
            _requests.ForEach(static request => request.Cancel(new CancellationToken(canceled: true)));
        }

        _waitTimer.Dispose();
    }

    private async Task<TResult> RunAsync<TResult>(IEnumerable<TResult?> steps, bool isFirst, bool isScript, CancellationToken cancellationToken) where TResult : class
    {
        cancellationToken.ThrowIfCancellationRequested();

        var request = new RevitRequest<TResult>(steps, _timeProvider.GetTimestamp()) { IsScript = isScript };

        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            _requests.Insert(isFirst ? 0 : _requests.Count, request);
            UpdateWaitTimer();
        }

        PostTimeSlice();

        using (cancellationToken.Register(() => request.Cancel(cancellationToken)))
        {
            return await request.Completion.ConfigureAwait(false);
        }
    }

    private void Remove(RevitRequest request)
    {
        lock (_lock)
        {
            _requests.Remove(request);
            UpdateWaitTimer();
        }
    }

    private void PostTimeSlice()
    {
        lock (_lock)
        {
            if (_isTimeSlicePosted || _isTimeSliceRunning || !IsWaiting())
            {
                return;
            }

            _isTimeSlicePosted = true;
        }

        if (!_revitThread.TryPost(RunTimeSlice))
        {
            lock (_lock)
            {
                _isTimeSlicePosted = false;
            }
        }
    }

    private void RunTimeSlice()
    {
        BeginTimeSlice();

        var timeSliceStart = _timeProvider.GetTimestamp();
        var stepStart = timeSliceStart;
        var longestStep = TimeSpan.Zero;

        while (FindNextRequest() is { } request)
        {
            request.RunStep();

            if (!request.HasNextStep)
            {
                Remove(request);
            }

            var stepEnd = _timeProvider.GetTimestamp();
            var stepTime = _timeProvider.GetElapsedTime(stepStart, stepEnd);
            longestStep = stepTime > longestStep ? stepTime : longestStep;
            stepStart = stepEnd;

            if (_timeProvider.GetElapsedTime(timeSliceStart, stepEnd) + longestStep > TimeSlice)
            {
                break;
            }
        }

        EndTimeSlice();
    }

    private void BeginTimeSlice()
    {
        bool isWaitOver;

        lock (_lock)
        {
            _isTimeSlicePosted = false;
            _isTimeSliceRunning = true;
            _timeSliceNumber++;

            isWaitOver = _waitReason is not null;
            _waitReason = null;
        }

        if (isWaitOver)
        {
            WaitReasonChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void EndTimeSlice()
    {
        lock (_lock)
        {
            _isTimeSliceRunning = false;
            _runningRequest = null;
            _lastTimeSliceEnd = _timeProvider.GetTimestamp();
            UpdateWaitTimer();
        }

        PostTimeSlice();
    }

    private RevitRequest? FindNextRequest()
    {
        lock (_lock)
        {
            _runningRequest = _requests.Count > 0 ? _requests[0] : null;

            return _runningRequest;
        }
    }

    private void CheckWait()
    {
        PostTimeSlice();

        int timeSliceNumber;
        RevitRequest? runningRequest;

        lock (_lock)
        {
            if ((_isTimeSliceRunning && _runningRequest is null) || (_waitReason is null && !_requests.Exists(request => IsWaitingFor(request, WaitNoticeTime))))
            {
                return;
            }

            timeSliceNumber = _timeSliceNumber;
            runningRequest = _runningRequest;
        }

        var waitReason = GetWaitReason(runningRequest);
        bool isReasonChanged;

        lock (_lock)
        {
            if (_timeSliceNumber != timeSliceNumber || _runningRequest != runningRequest)
            {
                return;
            }

            isReasonChanged = _waitReason != waitReason;
            _waitReason = waitReason;

            if (waitReason is { } reason)
            {
                _requests.FindAll(request => IsWaitingFor(request, StartTimeout)).ForEach(request => request.Fail(new ContractException(new RequestTimeoutError { WaitReason = reason })));
            }
        }

        if (isReasonChanged)
        {
            WaitReasonChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private WaitReason? GetWaitReason(RevitRequest? runningRequest)
    {
        var waitReason = _revitThread.GetWaitReason();

        if (runningRequest is null || waitReason is Contracts.Sessions.WaitReason.DialogOpen)
        {
            return waitReason;
        }

        return runningRequest.IsScript ? Contracts.Sessions.WaitReason.ScriptActive : null;
    }

    private bool IsWaitingFor(RevitRequest request, TimeSpan time)
    {
        return request != _runningRequest && !request.IsCompleted && _timeProvider.GetElapsedTime(Math.Max(request.ArrivalTime, _lastTimeSliceEnd)) >= time;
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

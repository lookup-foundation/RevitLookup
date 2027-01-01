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

namespace RevitLookup.Backend.Threading;

/// <summary>
///     Represents a request in the queue of the Revit thread.
/// </summary>
/// <param name="arrivalTime">The timestamp of the arrival in the queue.</param>
internal abstract class RevitRequest(long arrivalTime)
{
    /// <summary>
    ///     Gets the timestamp of the arrival in the queue.
    /// </summary>
    public long ArrivalTime { get; } = arrivalTime;

    /// <summary>
    ///     Gets a value indicating whether the request runs a script.
    /// </summary>
    public bool IsScript { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the client has the result, the failure, or the cancellation of the request.
    /// </summary>
    public abstract bool IsCompleted { get; }

    /// <summary>
    ///     Gets a value indicating whether the request has a further step.
    /// </summary>
    /// <remarks>Only the Revit thread reads the value. The next step of a canceled request ends its steps.</remarks>
    public bool HasNextStep { get; protected set; } = true;

    /// <summary>
    ///     Runs the next step on the Revit thread, or ends the steps of a completed request.
    /// </summary>
    public abstract void RunStep();

    /// <summary>
    ///     Cancels the task of the request.
    /// </summary>
    /// <param name="cancellationToken">The canceled token.</param>
    public abstract void Cancel(CancellationToken cancellationToken);

    /// <summary>
    ///     Completes the task of the request with an exception.
    /// </summary>
    /// <param name="exception">The cause of the failure.</param>
    public abstract void Fail(Exception exception);
}

/// <inheritdoc />
/// <typeparam name="TResult">The type of the result.</typeparam>
/// <param name="steps">The steps of the request. A step without a result returns <see langword="null" />.</param>
/// <param name="arrivalTime">The timestamp of the arrival in the queue.</param>
internal sealed class RevitRequest<TResult>(IEnumerable<TResult?> steps, long arrivalTime) : RevitRequest(arrivalTime) where TResult : class
{
    private readonly TaskCompletionSource<TResult> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly IEnumerator<TResult?> _steps = steps.GetEnumerator();

    /// <summary>
    ///     Gets the task that contains the first result of a step.
    /// </summary>
    public Task<TResult> Completion => _completion.Task;

    /// <inheritdoc />
    public override bool IsCompleted => _completion.Task.IsCompleted;

    /// <inheritdoc />
    public override void RunStep()
    {
        HasNextStep = false;

        try
        {
            if (IsCompleted)
            {
                _steps.Dispose();

                return;
            }

            if (!_steps.MoveNext())
            {
                throw new InvalidOperationException("The last step of the request returned no result.");
            }

            if (_steps.Current is not { } result)
            {
                HasNextStep = true;

                return;
            }

            _steps.Dispose();
            _completion.TrySetResult(result);
        }
        catch (Exception exception)
        {
            _completion.TrySetException(exception);
        }
    }

    /// <inheritdoc />
    public override void Cancel(CancellationToken cancellationToken)
    {
        _completion.TrySetCanceled(cancellationToken);
    }

    /// <inheritdoc />
    public override void Fail(Exception exception)
    {
        _completion.TrySetException(exception);
    }
}

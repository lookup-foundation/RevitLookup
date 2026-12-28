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

using RevitLookup.Contracts.Search;

namespace RevitLookup.Contracts.Tests.Connections;

/// <summary>
///     Represents a search that finds nothing until the test ends the request.
/// </summary>
internal sealed class FakeSearch : ISearch, IDisposable
{
    private readonly TaskCompletionSource<bool> _canceled = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> _disposed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    ///     Gets the exception that the search throws, or <see langword="null" /> if it waits for its cancellation.
    /// </summary>
    public Exception? Failure { get; init; }

    /// <summary>
    ///     Gets the task that completes when the add-in receives the request.
    /// </summary>
    public Task Started => _started.Task;

    /// <summary>
    ///     Gets the task that completes when the token of the request is canceled.
    /// </summary>
    public Task Canceled => _canceled.Task;

    /// <summary>
    ///     Gets the task that completes when the connection disposes the search.
    /// </summary>
    public Task Disposed => _disposed.Task;

    /// <inheritdoc />
    public async Task<FindElementsResult> FindAsync(FindElementsRequest request, CancellationToken cancellationToken)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        _started.TrySetResult(true);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            _canceled.TrySetResult(true);
            throw;
        }

        throw new InvalidOperationException("The delay is infinite.");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _disposed.TrySetResult(true);
    }
}

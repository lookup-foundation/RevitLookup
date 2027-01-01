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

namespace RevitLookup.Desktop.Inspector.Rows;

/// <summary>
///     Reads the content of the rows: first of the visible rows, then of the others in portions.
/// </summary>
/// <typeparam name="TRow">The type of the rows.</typeparam>
/// <remarks>
///     <para>Revit processes the requests one after another. A row that scrolls out of view cancels its request, and the visible rows take its turn.</para>
///     <para>The user interface thread calls the methods and receives the events.</para>
/// </remarks>
internal abstract class RowReader<TRow> where TRow : InspectorRow
{
    private ReadOperation? _operation;
    private int _position;
    private TRow[] _queue = [];
    private TaskCompletionSource? _sequence;
    private IReadOnlyList<TRow>? _visibleRows;

    /// <summary>
    ///     An event that is raised after each response.
    /// </summary>
    public event EventHandler? RowsRead;

    /// <summary>
    ///     An event that is raised when a failed request stops the reading.
    /// </summary>
    public event EventHandler<RequestFailedEventArgs>? Failed;

    /// <summary>
    ///     Gets a value indicating whether a row of the queue has no content.
    /// </summary>
    public bool HasUnreadRows => _queue.Skip(_position).Any(row => row.IsUnread);

    /// <summary>
    ///     Gets a value indicating whether a visible row has no content.
    /// </summary>
    /// <remarks>The property ignores a visible row that is read after all others.</remarks>
    public bool HasUnreadVisibleRows => SplitVisibleRows([.. VisibleRows.Where(row => row.IsUnread)], []).Any();

    /// <summary>
    ///     Gets or sets a value indicating whether a request for visible rows waits for the response to the previous one.
    /// </summary>
    /// <remarks>Between these requests, Revit processes the requests of other parts of the window. When the value becomes <see langword="false" />, the waiting requests start at once.</remarks>
    public bool IsSequential
    {
        get => _sequence is not null;
        set
        {
            if (value)
            {
                _sequence ??= new TaskCompletionSource();
                return;
            }

            var sequence = _sequence;
            _sequence = null;
            sequence?.SetResult();
        }
    }

    /// <summary>
    ///     Gets the rows that the list shows.
    /// </summary>
    protected IReadOnlyList<TRow> VisibleRows => _visibleRows ?? [];

    /// <summary>
    ///     Replaces the rows to read.
    /// </summary>
    /// <param name="rows">The rows in the order of the reading.</param>
    /// <remarks>The reading starts after the first call of <see cref="SetVisibleRows" />, because the visible rows are the first ones.</remarks>
    public void SetQueue(TRow[] rows)
    {
        _queue = rows;
        _position = 0;

        Read();
    }

    /// <summary>
    ///     Reads the visible rows before the others.
    /// </summary>
    /// <param name="rows">The visible rows.</param>
    public void SetVisibleRows(IReadOnlyList<TRow> rows)
    {
        _visibleRows = rows;
        _operation?.CancelHiddenRows(rows);

        Read();
    }

    /// <summary>
    ///     Splits the visible rows into requests again if this results in fewer requests.
    /// </summary>
    /// <remarks>If <see cref="IsSequential" /> is <see langword="true" />, the first request remains, because a new one would follow the requests of the other parts of the window.</remarks>
    public void ReduceRequests()
    {
        if (_operation is not { } operation)
        {
            return;
        }

        var requests = operation.Requests.Skip(IsSequential ? 1 : 0).ToArray();
        var rows = requests.SelectMany(request => request.Rows).Where(row => row.IsUnread && VisibleRows.Contains(row)).ToArray();
        if (SplitVisibleRows(rows, EnumerateQueue(operation)).Count() >= requests.Length)
        {
            return;
        }

        foreach (var request in requests.Reverse())
        {
            request.Cancel();
            operation.End(request);
        }

        ReadVisibleRows(operation);
    }

    /// <summary>
    ///     Cancels the requests.
    /// </summary>
    /// <remarks>The next call of <see cref="SetVisibleRows" /> continues the reading.</remarks>
    public void Stop()
    {
        _operation?.Cancel();
        _operation = null;
        _visibleRows = null;
    }

    /// <summary>
    ///     Reads rows and changes their content.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    protected abstract Task ReadAsync(IReadOnlyList<TRow> rows, CancellationToken cancellationToken);

    /// <summary>
    ///     Splits the visible rows into requests.
    /// </summary>
    /// <param name="rows">The visible rows without content.</param>
    /// <param name="queue">The other rows without content, which a request of visible rows can also contain.</param>
    /// <returns>The rows of each request in the order of the reading.</returns>
    protected abstract IEnumerable<TRow[]> SplitVisibleRows(TRow[] rows, IEnumerable<TRow> queue);

    /// <summary>
    ///     Selects the next portion of the other rows.
    /// </summary>
    /// <param name="rows">The rows without content in the order of the queue.</param>
    /// <returns>The portion, which is empty if <paramref name="rows" /> is empty.</returns>
    protected abstract TRow[] SelectNextRows(IEnumerable<TRow> rows);

    /// <summary>
    ///     Waits for the values that <see cref="SelectNextRows" /> requires.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>The visible rows don't wait.</remarks>
    protected virtual Task PrepareSelectionAsync()
    {
        return Task.CompletedTask;
    }

    private void Read()
    {
        if (_visibleRows is null)
        {
            return;
        }

        var operation = _operation ??= new ReadOperation();
        ReadVisibleRows(operation);

        if (!operation.IsReadingQueue)
        {
            _ = ReadQueueAsync(operation);
        }
    }

    private void ReadVisibleRows(ReadOperation operation)
    {
        var rows = VisibleRows.Where(operation.IsWaiting).ToArray();
        foreach (var part in SplitVisibleRows(rows, EnumerateQueue(operation).Except(rows)).ToArray())
        {
            _ = ReadPartAsync(operation, part);
        }
    }

    private async Task ReadPartAsync(ReadOperation operation, TRow[] rows)
    {
        var turn = _sequence is { } sequence && operation.LastRequest is { } previousRequest ? Task.WhenAny(previousRequest.Completion, sequence.Task) : Task.CompletedTask;

        using var request = operation.Start(rows);
        int unreadCount;

        await turn.WaitAsync(request.Token).ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);

        if (request.Token.IsCancellationRequested)
        {
            return;
        }

        do
        {
            unreadCount = rows.Length;
            await ReadAsync(operation, rows, request.Token);
            rows = rows.Where(row => row.IsUnread).ToArray();
        } while (rows.Length < unreadCount && rows.Any(VisibleRows.Contains) && !request.Token.IsCancellationRequested);
    }

    private async Task ReadQueueAsync(ReadOperation operation)
    {
        operation.IsReadingQueue = true;

        while (await WaitForVisibleRowsAsync(operation) && SelectNextRows(EnumerateQueue(operation)) is { Length: > 0 } rows)
        {
            operation.Reserve(rows);
            await ReadAsync(operation, rows, operation.Token);
            operation.Release(rows);

            if (!operation.IsCanceled)
            {
                ReadVisibleRows(operation);
            }
        }

        operation.IsReadingQueue = false;
    }

    private async Task<bool> WaitForVisibleRowsAsync(ReadOperation operation)
    {
        await PrepareSelectionAsync();

        return await operation.WaitForVisibleRowsAsync();
    }

    private async Task ReadAsync(ReadOperation operation, TRow[] rows, CancellationToken cancellationToken)
    {
        try
        {
            await ReadAsync(rows, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            if (!operation.IsCanceled)
            {
                Stop();
                Failed?.Invoke(this, new RequestFailedEventArgs(exception));
            }

            return;
        }

        if (!operation.IsCanceled)
        {
            RowsRead?.Invoke(this, EventArgs.Empty);
        }
    }

    private IEnumerable<TRow> EnumerateQueue(ReadOperation operation)
    {
        while (_position < _queue.Length && !_queue[_position].IsUnread)
        {
            _position++;
        }

        return _queue.Skip(_position).Where(operation.IsWaiting);
    }

    /// <summary>
    ///     Represents the requests between two calls of <see cref="Stop" />.
    /// </summary>
    private sealed class ReadOperation
    {
        private readonly CancellationTokenSource _cancellation = new();
        private readonly List<Request> _requests = [];
        private readonly HashSet<TRow> _reservedRows = [];

        /// <summary>
        ///     Gets the token that cancels each request.
        /// </summary>
        public CancellationToken Token => _cancellation.Token;

        /// <summary>
        ///     Gets a value indicating whether the reading ended.
        /// </summary>
        public bool IsCanceled => _cancellation.IsCancellationRequested;

        /// <summary>
        ///     Gets or sets a value indicating whether the reading of the queue is active.
        /// </summary>
        public bool IsReadingQueue { get; set; }

        /// <summary>
        ///     Gets the active requests for visible rows in the order of their start.
        /// </summary>
        public IReadOnlyList<Request> Requests => _requests;

        /// <summary>
        ///     Gets the last request for visible rows, or <see langword="null" /> if no request is active.
        /// </summary>
        public Request? LastRequest => _requests.LastOrDefault();

        /// <summary>
        ///     Determines whether a row has neither content nor an active request.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <returns><see langword="true" /> if the row requires a request; otherwise, <see langword="false" />.</returns>
        public bool IsWaiting(TRow row)
        {
            return row.IsUnread && !_reservedRows.Contains(row);
        }

        /// <summary>
        ///     Excludes rows from the other requests.
        /// </summary>
        /// <param name="rows">The rows.</param>
        public void Reserve(TRow[] rows)
        {
            _reservedRows.UnionWith(rows);
        }

        /// <summary>
        ///     Returns rows to the other requests.
        /// </summary>
        /// <param name="rows">The rows.</param>
        public void Release(TRow[] rows)
        {
            _reservedRows.ExceptWith(rows);
        }

        /// <summary>
        ///     Starts a request for visible rows.
        /// </summary>
        /// <param name="rows">The rows.</param>
        /// <returns>The request, whose disposal ends it.</returns>
        public Request Start(TRow[] rows)
        {
            var request = new Request(this, rows);
            _requests.Add(request);
            Reserve(rows);

            return request;
        }

        /// <summary>
        ///     Waits until the requests for visible rows end.
        /// </summary>
        /// <returns>
        ///     A task that represents the asynchronous operation.
        ///     The task result is <see langword="true" /> if the reading continues; otherwise, <see langword="false" />.
        /// </returns>
        public async Task<bool> WaitForVisibleRowsAsync()
        {
            while (_requests.Count > 0)
            {
                await _requests[^1].Completion;
            }

            return !IsCanceled;
        }

        /// <summary>
        ///     Removes a completed or a canceled request.
        /// </summary>
        /// <param name="request">The request.</param>
        public void End(Request request)
        {
            // Another request can already contain the rows of a canceled one
            if (_requests.Remove(request))
            {
                Release(request.Rows);
            }
        }

        /// <summary>
        ///     Cancels the requests without a visible row.
        /// </summary>
        /// <param name="visibleRows">The visible rows.</param>
        public void CancelHiddenRows(IReadOnlyList<TRow> visibleRows)
        {
            // The end of a request starts the one that waits for it, therefore the last request is canceled first
            while (_requests.FindLast(activeRequest => !activeRequest.Token.IsCancellationRequested && !activeRequest.Rows.Any(visibleRows.Contains)) is { } request)
            {
                request.Cancel();
            }
        }

        /// <summary>
        ///     Cancels each request.
        /// </summary>
        public void Cancel()
        {
            _cancellation.Cancel();
        }
    }

    /// <summary>
    ///     Represents a request for visible rows.
    /// </summary>
    /// <param name="operation">The operation with the request.</param>
    /// <param name="rows">The rows.</param>
    private sealed class Request(ReadOperation operation, TRow[] rows) : IDisposable
    {
        private readonly CancellationTokenSource _cancellation = CancellationTokenSource.CreateLinkedTokenSource(operation.Token);
        private readonly TaskCompletionSource _completion = new();

        /// <summary>
        ///     Gets the rows.
        /// </summary>
        public TRow[] Rows => rows;

        /// <summary>
        ///     Gets the token that cancels the request.
        /// </summary>
        public CancellationToken Token => _cancellation.Token;

        /// <summary>
        ///     Gets the task that completes after the end of the request.
        /// </summary>
        public Task Completion => _completion.Task;

        /// <summary>
        ///     Cancels the request.
        /// </summary>
        public void Cancel()
        {
            _cancellation.Cancel();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            operation.End(this);
            _cancellation.Dispose();
            _completion.SetResult();
        }
    }
}

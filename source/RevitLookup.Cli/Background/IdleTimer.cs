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

namespace RevitLookup.Cli.Background;

/// <summary>
///     Ends the background process five minutes after its last connection.
/// </summary>
internal sealed class IdleTimer : IDisposable
{
    /// <summary>
    ///     The time without a connection.
    /// </summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromMinutes(5);

    private readonly CancellationTokenSource _elapsed = new();
    private readonly Lock _lock = new();
    private readonly ITimer _timer;
    private int _connectionCount;

    /// <summary>
    ///     Initializes a new instance of the <see cref="IdleTimer" /> class.
    /// </summary>
    /// <param name="timeProvider">The clock of the timeout.</param>
    /// <remarks>The timeout starts immediately.</remarks>
    public IdleTimer(TimeProvider timeProvider)
    {
        _timer = timeProvider.CreateTimer(_ => End(), state: null, Timeout, System.Threading.Timeout.InfiniteTimeSpan);
    }

    /// <summary>
    ///     Gets the token that is canceled after the timeout.
    /// </summary>
    public CancellationToken Elapsed => _elapsed.Token;

    /// <summary>
    ///     Counts a new connection and stops the timeout.
    /// </summary>
    public void AddConnection()
    {
        lock (_lock)
        {
            _connectionCount++;
            _timer.Change(System.Threading.Timeout.InfiniteTimeSpan, System.Threading.Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>
    ///     Removes a closed connection. The last one starts the timeout.
    /// </summary>
    public void RemoveConnection()
    {
        lock (_lock)
        {
            if (--_connectionCount == 0)
            {
                _timer.Change(Timeout, System.Threading.Timeout.InfiniteTimeSpan);
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _timer.Dispose();
    }

    private void End()
    {
        lock (_lock)
        {
            // A client can connect between the end of the timeout and the callback
            if (_connectionCount > 0)
            {
                return;
            }
        }

        _elapsed.Cancel();
    }
}

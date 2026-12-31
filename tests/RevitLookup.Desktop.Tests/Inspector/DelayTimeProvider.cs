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

using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;

namespace RevitLookup.Desktop.Tests.Inspector;

/// <summary>
///     Provides the time that a test advances and the delays that the application started.
/// </summary>
internal sealed class DelayTimeProvider : FakeTimeProvider
{
    private readonly ConcurrentQueue<TimeSpan> _delays = [];

    /// <summary>
    ///     Determines whether the application started a delay.
    /// </summary>
    /// <param name="delay">The delay.</param>
    /// <returns><see langword="true" /> if the application started the delay; otherwise, <see langword="false" />.</returns>
    public bool HasStarted(TimeSpan delay)
    {
        return _delays.Contains(delay);
    }

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = base.CreateTimer(callback, state, dueTime, period);
        _delays.Enqueue(dueTime);

        return timer;
    }
}

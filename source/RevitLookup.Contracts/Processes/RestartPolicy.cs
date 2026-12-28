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

namespace RevitLookup.Contracts.Processes;

/// <summary>
///     Counts the failures of a process that the add-in starts.
/// </summary>
/// <param name="timeProvider">The clock of the failures.</param>
internal sealed class RestartPolicy(TimeProvider timeProvider)
{
    /// <summary>
    ///     The number of failures within <see cref="Period" /> after which the add-in reports the process.
    /// </summary>
    public const int FailureLimit = 3;

    /// <summary>
    ///     The period of the count.
    /// </summary>
    private static readonly TimeSpan Period = TimeSpan.FromMinutes(5);

    private readonly Queue<DateTimeOffset> _failures = new();
    private readonly Lock _lock = new();

    /// <summary>
    ///     Counts a failure.
    /// </summary>
    /// <returns><see langword="true" /> if the number of failures equals the limit; otherwise, <see langword="false" />.</returns>
    /// <remarks>After the limit, the count starts from zero.</remarks>
    public bool RecordFailure()
    {
        var now = timeProvider.GetUtcNow();

        lock (_lock)
        {
            _failures.Enqueue(now);
            while (now - _failures.Peek() > Period)
            {
                _failures.Dequeue();
            }

            if (_failures.Count < FailureLimit)
            {
                return false;
            }

            _failures.Clear();

            return true;
        }
    }
}

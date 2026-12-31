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

namespace RevitLookup.Testing.Timing;

/// <summary>
///     Waits for a state that no event reports.
/// </summary>
internal static class Polling
{
    /// <summary>
    ///     Waits until a condition is true.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static Task WaitUntilAsync([InstantHandle(RequireAwait = true)] Func<bool> condition, CancellationToken cancellationToken)
    {
        return WaitUntilAsync(() => Task.FromResult(condition()), cancellationToken);
    }

    /// <summary>
    ///     Waits until the result of an asynchronous condition is true.
    /// </summary>
    /// <param name="condition">The condition.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public static async Task WaitUntilAsync([InstantHandle(RequireAwait = true)] Func<Task<bool>> condition, CancellationToken cancellationToken)
    {
        while (!await condition())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        }
    }
}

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

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Measures the time between requests and their responses.
/// </summary>
/// <param name="timeProvider">The clock.</param>
/// <remarks>The time ends when the response arrives. A busy user interface thread processes the response later. This wait isn't a part of the time.</remarks>
internal sealed class ResponseTimer(TimeProvider timeProvider)
{
    /// <summary>
    ///     Gets the total time of the completed requests.
    /// </summary>
    public TimeSpan Elapsed { get; private set; }

    /// <summary>
    ///     Waits for a response and adds its time to <see cref="Elapsed" />.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="request">The request.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the response.
    /// </returns>
    /// <remarks>A failed request adds no time.</remarks>
    public async Task<TResult> MeasureAsync<TResult>(Task<TResult> request)
    {
        var startTimestamp = timeProvider.GetTimestamp();
        // The code after await waits for the user interface thread. The synchronous continuation runs on the thread that completes the request.
        var responseTime = request.ContinueWith(_ => timeProvider.GetElapsedTime(startTimestamp), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        var response = await request;
        Elapsed += await responseTime;

        return response;
    }
}

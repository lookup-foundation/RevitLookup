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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Reads the descriptions of the objects for all parts of the window.
/// </summary>
/// <param name="inspection">The contract that describes the objects.</param>
/// <param name="generalSettings">The settings with the units.</param>
/// <remarks>
///     The tree and the list describe the same object after a selection. One request is sufficient for both, because Revit processes the requests one after another.
///     The user interface thread calls the methods.
/// </remarks>
internal sealed class ObjectDescriptions(IInspection inspection, SettingsFile<GeneralSettings> generalSettings)
{
    private SharedRequest? _request;

    /// <summary>
    ///     Reads the descriptions of objects.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="timer">The timer of the response, or <see langword="null" />.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the objects in the order of <paramref name="objectIds" />.
    /// </returns>
    /// <remarks>The calls of one turn of the user interface thread share a request. Revit cancels it after the cancellation of all calls.</remarks>
    public async Task<IReadOnlyList<InspectedObject>> ReadAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken, ResponseTimer? timer = null)
    {
        if (_request is not { Cancellation.IsCancellationRequested: false } request || !request.ObjectIds.SequenceEqual(objectIds))
        {
            request = CreateRequest(objectIds);
        }

        request.CallCount++;

        try
        {
            var reading = request.Reading.WaitAsync(cancellationToken);

            return (await (timer?.MeasureAsync(reading) ?? reading)).Objects;
        }
        finally
        {
            request.CallCount--;

            if (request.CallCount == 0)
            {
                _ = EndAsync(request);
            }
        }
    }

    private SharedRequest CreateRequest(IReadOnlyList<string> objectIds)
    {
        var cancellation = new CancellationTokenSource();
        var request = new SharedRequest(objectIds, inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = objectIds, Units = generalSettings.Current.UnitSystem }, cancellation.Token), cancellation);
        _request = request;
        _ = ForgetAsync(request);

        return request;
    }

    // A later call requires the current state of the model
    private async Task ForgetAsync(SharedRequest request)
    {
        await Task.Yield();

        if (_request == request)
        {
            _request = null;
        }
    }

    // The log of the connection contains the error of a request that Revit rejects after the cancellation
    private static async Task EndAsync(SharedRequest request)
    {
        // A fast response can arrive before the second call of the turn
        if (!request.Reading.IsCompleted)
        {
            request.Cancellation.Cancel();
        }

        await ((Task)request.Reading).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private sealed class SharedRequest(IReadOnlyList<string> objectIds, Task<DescribeObjectsResult> reading, CancellationTokenSource cancellation)
    {
        public IReadOnlyList<string> ObjectIds { get; } = objectIds;

        public Task<DescribeObjectsResult> Reading { get; } = reading;

        public CancellationTokenSource Cancellation { get; } = cancellation;

        public int CallCount { get; set; }
    }
}

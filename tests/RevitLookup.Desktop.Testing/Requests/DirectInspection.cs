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
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Testing.Headless;

namespace RevitLookup.Desktop.Testing.Requests;

/// <summary>
///     Represents the inspection of an emulated Revit without a connection between the processes.
/// </summary>
/// <param name="inspection">The emulated inspection.</param>
/// <param name="requests">The requests of the test.</param>
/// <remarks><see cref="FrameRecorder{TContent}" /> waits for the responses, therefore the clock of the test determines the moment of each one.</remarks>
internal sealed class DirectInspection(IInspection inspection, DirectRequests requests) : IInspection
{
    private readonly List<Task> _readings = [];

    /// <summary>
    ///     Gets or sets the time during which the user interface thread is blocked after the response with the next descriptions.
    /// </summary>
    /// <remarks>The next request for descriptions resets the property.</remarks>
    public TimeSpan BlockedTime { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether a description arrives after the values that Revit reads together with it.
    /// </summary>
    /// <remarks>Revit completes the requests of one time slice together, and their responses have no fixed order.</remarks>
    public bool IsDescriptionLast { get; set; }

    /// <summary>
    ///     Gets the identifiers of the objects in each request for descriptions.
    /// </summary>
    public List<IReadOnlyList<string>> DescribedObjects { get; } = [];

    /// <summary>
    ///     Gets the number of the requested pictures.
    /// </summary>
    public int PreviewRequestCount { get; private set; }

    /// <inheritdoc />
    public Task<InspectedObject> OpenAsync(OpenObjectRequest request, CancellationToken cancellationToken)
    {
        return requests.SendAsync(() => inspection.OpenAsync(request, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task<DescribeObjectsResult> DescribeAsync(DescribeObjectsRequest request, CancellationToken cancellationToken)
    {
        var blockedTime = BlockedTime;
        BlockedTime = TimeSpan.Zero;
        DescribedObjects.Add(request.ObjectIds);

        return requests.ReceiveWhileBlockedAsync(DescribeNowAsync(), blockedTime);

        async Task<DescribeObjectsResult> DescribeNowAsync()
        {
            var result = await requests.SendAsync(() => inspection.DescribeAsync(request, cancellationToken), cancellationToken);
            if (IsDescriptionLast)
            {
                await Task.WhenAll(_readings.Where(static reading => !reading.IsCompleted));
            }

            return result;
        }
    }

    /// <inheritdoc />
    public Task<GetItemsResult> GetItemsAsync(GetItemsRequest request, CancellationToken cancellationToken)
    {
        return requests.SendAsync(() => inspection.GetItemsAsync(request, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task<InspectedMembers> GetMembersAsync(GetMembersRequest request, CancellationToken cancellationToken)
    {
        return requests.SendAsync(() => inspection.GetMembersAsync(request, cancellationToken), cancellationToken, requiresRevit: false);
    }

    /// <inheritdoc />
    /// <remarks>The result has the times of the members by the clock of the test. LookupEngine measures them by the clock of the computer.</remarks>
    public Task<ReadMembersResult> ReadMembersAsync(ReadMembersRequest request, CancellationToken cancellationToken)
    {
        var reading = ReadNowAsync(request, cancellationToken);
        _readings.Add(reading);

        return reading;
    }

    /// <inheritdoc />
    public Task<InspectedMember> EvaluateAsync(EvaluateMemberRequest request, CancellationToken cancellationToken)
    {
        return requests.SendAsync(() => inspection.EvaluateAsync(request, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task<ObjectPreview> GetPreviewAsync(GetPreviewRequest request, CancellationToken cancellationToken)
    {
        PreviewRequestCount++;

        return requests.SendAsync(() => inspection.GetPreviewAsync(request, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task<ConvertNumberResult> ConvertAsync(ConvertNumberRequest request, CancellationToken cancellationToken)
    {
        return requests.SendAsync(() => inspection.ConvertAsync(request, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
    {
        return requests.SendAsync(() => inspection.RunActionAsync(request, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task ReleaseAsync(ReleaseObjectsRequest request, CancellationToken cancellationToken)
    {
        return inspection.ReleaseAsync(request, cancellationToken);
    }

    private async Task<ReadMembersResult> ReadNowAsync(ReadMembersRequest request, CancellationToken cancellationToken)
    {
        var result = await requests.SendAsync(() => inspection.ReadMembersAsync(request with { TimeLimitMilliseconds = int.MaxValue }, cancellationToken), cancellationToken);

        return new ReadMembersResult { Objects = [..result.Objects.Select(inspectedObject => inspectedObject with { Members = [..inspectedObject.Members.Select(ReplaceTime)] })] };
    }

    private InspectedMember ReplaceTime(InspectedMember member)
    {
        return member.ComputationMilliseconds is null ? member : member with { ComputationMilliseconds = requests.GetDuration(member.Name).TotalMilliseconds };
    }
}

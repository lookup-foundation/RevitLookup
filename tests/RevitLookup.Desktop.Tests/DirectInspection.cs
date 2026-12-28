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

namespace RevitLookup.Desktop.Tests;

/// <summary>
///     Represents the inspection of an emulated Revit without a connection between the processes.
/// </summary>
/// <param name="inspection">The emulated inspection.</param>
/// <remarks>All requests run on the thread of the test in the order of their calls, therefore the clock of the test determines the moment of each response.</remarks>
internal sealed class DirectInspection(IInspection inspection) : IInspection
{
    /// <summary>
    ///     Gets the number of the requested pictures.
    /// </summary>
    public int PreviewRequestCount { get; private set; }

    /// <inheritdoc />
    public Task<InspectedObject> OpenAsync(OpenObjectRequest request, CancellationToken cancellationToken)
    {
        return DirectRequest.SendAsync(() => inspection.OpenAsync(request, cancellationToken));
    }

    /// <inheritdoc />
    public Task<DescribeObjectsResult> DescribeAsync(DescribeObjectsRequest request, CancellationToken cancellationToken)
    {
        return DirectRequest.SendAsync(() => inspection.DescribeAsync(request, cancellationToken));
    }

    /// <inheritdoc />
    public Task<GetItemsResult> GetItemsAsync(GetItemsRequest request, CancellationToken cancellationToken)
    {
        return DirectRequest.SendAsync(() => inspection.GetItemsAsync(request, cancellationToken));
    }

    /// <inheritdoc />
    public Task<InspectedMembers> GetMembersAsync(GetMembersRequest request, CancellationToken cancellationToken)
    {
        return DirectRequest.SendAsync(() => inspection.GetMembersAsync(request, cancellationToken));
    }

    /// <inheritdoc />
    public Task<ReadMembersResult> ReadAsync(ReadMembersRequest request, CancellationToken cancellationToken)
    {
        return DirectRequest.SendAsync(() => inspection.ReadAsync(request, cancellationToken));
    }

    /// <inheritdoc />
    public Task<InspectedMember> EvaluateAsync(EvaluateMemberRequest request, CancellationToken cancellationToken)
    {
        return DirectRequest.SendAsync(() => inspection.EvaluateAsync(request, cancellationToken));
    }

    /// <inheritdoc />
    public Task<ObjectPreview> GetPreviewAsync(GetPreviewRequest request, CancellationToken cancellationToken)
    {
        PreviewRequestCount++;

        return DirectRequest.SendAsync(() => inspection.GetPreviewAsync(request, cancellationToken));
    }

    /// <inheritdoc />
    public Task<ConvertNumberResult> ConvertAsync(ConvertNumberRequest request, CancellationToken cancellationToken)
    {
        return DirectRequest.SendAsync(() => inspection.ConvertAsync(request, cancellationToken));
    }

    /// <inheritdoc />
    public Task ReleaseAsync(ReleaseObjectsRequest request, CancellationToken cancellationToken)
    {
        return inspection.ReleaseAsync(request, cancellationToken);
    }
}

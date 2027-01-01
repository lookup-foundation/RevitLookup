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

using System.Globalization;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Desktop.Benchmarks;

/// <summary>
///     Represents an object whose members respond at once.
/// </summary>
/// <param name="memberCount">The number of the members.</param>
internal sealed class SampleInspection(int memberCount) : IInspection
{
    private readonly InspectedMember[] _members = Enumerable.Range(0, memberCount).Select(CreateMember).ToArray();

    /// <summary>
    ///     Gets or sets the time of an evaluated member.
    /// </summary>
    public double EvaluationMilliseconds { get; set; }

    /// <inheritdoc />
    public Task<InspectedObject> OpenAsync(OpenObjectRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public Task<DescribeObjectsResult> DescribeAsync(DescribeObjectsRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new DescribeObjectsResult { Objects = request.ObjectIds.Select(id => new InspectedObject { ObjectId = id, Path = id, Name = id, Type = "Sample", BaseTypes = [], Actions = [] }).ToArray() });
    }

    /// <inheritdoc />
    public Task<GetItemsResult> GetItemsAsync(GetItemsRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public Task<InspectedMembers> GetMembersAsync(GetMembersRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new InspectedMembers { ObjectId = request.ObjectId, Members = _members });
    }

    /// <inheritdoc />
    public Task<ReadMembersResult> ReadMembersAsync(ReadMembersRequest request, CancellationToken cancellationToken)
    {
        var members = request.MemberPaths!.Select(path => Evaluate(path, GetIndex(path) + 1)).ToArray();

        return Task.FromResult(new ReadMembersResult { Objects = [new InspectedMembers { ObjectId = request.ObjectIds[0], Members = members }] });
    }

    /// <inheritdoc />
    public Task<InspectedMember> EvaluateAsync(EvaluateMemberRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(Evaluate(request.MemberName, EvaluationMilliseconds));
    }

    /// <inheritdoc />
    public Task<ObjectPreview> GetPreviewAsync(GetPreviewRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public Task<ConvertNumberResult> ConvertAsync(ConvertNumberRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public Task ReleaseAsync(ReleaseObjectsRequest request, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private static InspectedMember CreateMember(int index)
    {
        return new InspectedMember
        {
            Kind = MemberKind.Property,
            Name = string.Create(CultureInfo.InvariantCulture, $"Member{index}"),
            DeclaringType = "Sample",
            ReturnType = "System.Boolean",
            CanWrite = false,
            State = MemberState.Pending
        };
    }

    private static int GetIndex(string path)
    {
        return int.Parse(path.AsSpan("Member".Length), CultureInfo.InvariantCulture);
    }

    private InspectedMember Evaluate(string path, double milliseconds)
    {
        return _members[GetIndex(path)] with { State = MemberState.Evaluated, Value = new BooleanValue { Value = true, Text = "true" }, ComputationMilliseconds = milliseconds, AllocatedBytes = 1024 };
    }
}

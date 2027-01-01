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
///     Represents a set of objects whose values respond at once.
/// </summary>
/// <remarks>An object has 110 members: 60 have the same value in the set, 20 have one of 10 texts, 20 have one of 500 lengths, and 10 have another value in each object.</remarks>
internal sealed class SampleObjects : IInspection
{
    /// <summary>
    ///     The index of the first member with a length.
    /// </summary>
    public const int LengthIndex = 80;

    private const int TextIndex = 60;
    private const int UniqueIndex = 100;
    private const int MemberCount = 110;
    private const int TextCount = 10;
    private const int LengthCount = 500;

    private readonly InspectedMember[] _commonMembers = [..Enumerable.Range(0, TextIndex).Select(index => CreateMember(index, new BooleanValue { Value = true, Text = "true" }))];
    private readonly InspectedMember[][] _lengthMembers = CreateMembers(LengthIndex, UniqueIndex, LengthCount, CreateLength);
    private readonly InspectedMember[][] _textMembers = CreateMembers(TextIndex, LengthIndex, TextCount, number => CreateText($"Type {number}"));

    /// <summary>
    ///     Creates the description of an object.
    /// </summary>
    /// <param name="index">The index of the object.</param>
    /// <returns>The description.</returns>
    public static InspectedObject CreateObject(int index)
    {
        return new InspectedObject { ObjectId = CreateId(index), Path = "Sample", Name = string.Create(CultureInfo.InvariantCulture, $"Object {index % LengthCount}"), Type = "Sample", BaseTypes = [], Actions = [] };
    }

    /// <summary>
    ///     Creates the identifier of an object.
    /// </summary>
    /// <param name="index">The index of the object.</param>
    /// <returns>The identifier.</returns>
    public static string CreateId(int index)
    {
        return string.Create(CultureInfo.InvariantCulture, $"o:{index}");
    }

    /// <summary>
    ///     Creates the members of an object with their values.
    /// </summary>
    /// <param name="index">The index of the object.</param>
    /// <returns>The members.</returns>
    public InspectedMember[] CreateMembers(int index)
    {
        var members = new InspectedMember[MemberCount];
        _commonMembers.CopyTo(members, 0);

        for (var position = TextIndex; position < LengthIndex; position++)
        {
            members[position] = _textMembers[position - TextIndex][(index + position) % TextCount];
        }

        for (var position = LengthIndex; position < UniqueIndex; position++)
        {
            members[position] = _lengthMembers[position - LengthIndex][index * position % LengthCount];
        }

        for (var position = UniqueIndex; position < MemberCount; position++)
        {
            members[position] = CreateMember(position, CreateText(string.Create(CultureInfo.InvariantCulture, $"{position}-{index}")));
        }

        return members;
    }

    /// <inheritdoc />
    public Task<InspectedObject> OpenAsync(OpenObjectRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public Task<DescribeObjectsResult> DescribeAsync(DescribeObjectsRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new DescribeObjectsResult { Objects = [..request.ObjectIds.Select(id => CreateObject(GetIndex(id)))] });
    }

    /// <inheritdoc />
    public Task<GetItemsResult> GetItemsAsync(GetItemsRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public Task<InspectedMembers> GetMembersAsync(GetMembersRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new InspectedMembers { ObjectId = request.ObjectId, Members = CreateMembers(GetIndex(request.ObjectId)) });
    }

    /// <inheritdoc />
    public Task<ReadMembersResult> ReadMembersAsync(ReadMembersRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ReadMembersResult { Objects = [..request.ObjectIds.Select(id => new InspectedMembers { ObjectId = id, Members = CreateMembers(GetIndex(id)) })] });
    }

    /// <inheritdoc />
    public Task<InspectedMember> EvaluateAsync(EvaluateMemberRequest request, CancellationToken cancellationToken)
    {
        throw new NotSupportedException();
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

    private static InspectedMember[][] CreateMembers(int startIndex, int endIndex, int valueCount, Func<int, InspectedValue> createValue)
    {
        return [..Enumerable.Range(startIndex, endIndex - startIndex).Select(index => Enumerable.Range(0, valueCount).Select(number => CreateMember(index, createValue(number))).ToArray())];
    }

    private static InspectedMember CreateMember(int index, InspectedValue value)
    {
        return new InspectedMember
        {
            Kind = MemberKind.Property,
            Name = string.Create(CultureInfo.InvariantCulture, $"Member{index}"),
            DeclaringType = "Sample",
            ReturnType = "System.Object",
            CanWrite = false,
            State = MemberState.Evaluated,
            Value = value
        };
    }

    private static TextValue CreateText(string text)
    {
        return new TextValue { Text = text };
    }

    private static QuantityValue CreateLength(int number)
    {
        var millimeters = 1000 + number * 25;

        return new QuantityValue { Text = string.Create(CultureInfo.InvariantCulture, $"{millimeters} mm"), Value = millimeters, Unit = "mm", InternalValue = millimeters / 304.8 };
    }

    private static int GetIndex(string objectId)
    {
        return int.Parse(objectId.AsSpan("o:".Length), CultureInfo.InvariantCulture);
    }
}

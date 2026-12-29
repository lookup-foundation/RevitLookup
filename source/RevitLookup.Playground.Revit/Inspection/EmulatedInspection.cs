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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Units;
using RevitLookup.Playground.Revit.Sessions;
using StreamJsonRpc;
using StreamJsonRpc.Protocol;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Opens the objects of the emulated Revit and reads their members.
/// </summary>
/// <param name="revit">The Revit with the document.</param>
/// <param name="queue">The queue of the requests.</param>
/// <param name="objects">The open objects.</param>
/// <param name="members">The members of the classes.</param>
/// <param name="reader">The reader of the objects.</param>
/// <param name="evaluator">The evaluator of the methods.</param>
internal sealed class EmulatedInspection(EmulatedRevit revit, RequestQueue queue, OpenObjects objects, ObjectMembers members, ObjectReader reader, MemberEvaluator evaluator) : IInspection
{
    private static readonly MemberFilter DefaultFilter = new();

    /// <inheritdoc />
    public Task<InspectedObject> OpenAsync(OpenObjectRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var document = request.DocumentId is { } documentId ? revit.Session.FindDocument(documentId) ?? throw new ContractException(new DocumentClosedError()) : revit.Session.Document;

            return DescribeSelected(reader.Open(request.Path, document), request.Units);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<DescribeObjectsResult> DescribeAsync(DescribeObjectsRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            if (request.ObjectIds.Any(id => GetObject(id).Item is SampleElement element && (revit.ShouldFailReading || revit.UnreadableElements.Contains(element))))
            {
                throw CreateReadingException();
            }

            return new DescribeObjectsResult
            {
                Objects = request.ObjectIds is [var objectId]
                    ? [DescribeSelected(GetObject(objectId), request.Units)]
                    : request.ObjectIds.Select(id => reader.Describe(GetObject(id), request.Units) with { Actions = [] }).ToArray()
            };
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<GetItemsResult> GetItemsAsync(GetItemsRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var collection = GetObject(request.ObjectId);
            objects.SetParametersFound(collection.Id);

            return new GetItemsResult { ObjectIds = reader.OpenItems(collection).Select(static item => item.Id).ToArray() };
        }, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    ///     The result contains the parameters of an element after <see cref="OpenAsync" /> or a <see cref="DescribeAsync" /> that requests only this element.
    ///     The result for a collection of the parameters of one element also contains them after <see cref="GetItemsAsync" />.
    /// </remarks>
    public Task<InspectedMembers> GetMembersAsync(GetMembersRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = revit.Run(() =>
        {
            var hasParameters = objects.HasFoundParameters(request.ObjectId);

            return new InspectedMembers
            {
                ObjectId = request.ObjectId,
                Members = members.GetMembers(GetObject(request.ObjectId).Item)
                    .Where(member => member.Matches(request.Filter) && (hasParameters || member.Parameter is null))
                    .Select(static member => member.Description)
                    .ToArray()
            };
        });

        return Task.FromResult(result);
    }

    /// <inheritdoc />
    /// <remarks>The time limit applies to the sum of <see cref="InspectedMember.ComputationMilliseconds" />. A response contains at least one value.</remarks>
    public Task<ReadMembersResult> ReadAsync(ReadMembersRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var format = new ValueFormat(request.MaxItemCount, request.MaxTextLength, request.Units);
            var elapsedMilliseconds = 0d;

            return new ReadMembersResult { Objects = request.ObjectIds.Select(id => ReadObject(GetObject(id))).ToArray() };

            InspectedMembers ReadObject(OpenObject openObject)
            {
                var results = request.MemberPaths is { } paths
                    ? paths.Select(path => ReadMember(() => reader.Read(openObject, path, format), () => reader.ReadDeclaration(openObject, path)))
                    : members.GetMembers(openObject.Item).Where(static member => member.Matches(DefaultFilter)).Select(member => ReadMember(() => reader.Read(openObject, member, format), () => member.Description));

                return new InspectedMembers { ObjectId = openObject.Id, Members = results.ToArray() };
            }

            InspectedMember ReadMember(Func<InspectedMember> read, Func<InspectedMember> readDeclaration)
            {
                if (elapsedMilliseconds >= request.TimeLimitMilliseconds && elapsedMilliseconds > 0)
                {
                    return readDeclaration();
                }

                var member = ApplyDuration(read());
                elapsedMilliseconds += member.ComputationMilliseconds ?? 0;

                return member;
            }
        }, GetDuration, cancellationToken);
    }

    /// <inheritdoc />
    public Task<InspectedMember> EvaluateAsync(EvaluateMemberRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() => ApplyDuration(evaluator.Evaluate(GetObject(request.ObjectId), request)), GetDuration, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ConvertNumberResult> ConvertAsync(ConvertNumberRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() =>
        {
            var units = GetUnits(GetObject(request.ObjectId), request.Units);

            return new ConvertNumberResult
            {
                Length = units.Convert(new SampleQuantity(request.Value, QuantityKind.Length)),
                Area = units.Convert(new SampleQuantity(request.Value, QuantityKind.Area)),
                Volume = units.Convert(new SampleQuantity(request.Value, QuantityKind.Volume)),
                Angle = units.Convert(new SampleQuantity(request.Value, QuantityKind.Angle))
            };
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ObjectPreview> GetPreviewAsync(GetPreviewRequest request, CancellationToken cancellationToken)
    {
        return queue.RunAsync(() => CreatePreview(GetObject(request.ObjectId), request), cancellationToken);
    }

    /// <inheritdoc />
    public Task ReleaseAsync(ReleaseObjectsRequest request, CancellationToken cancellationToken)
    {
        objects.Release(request.ObjectIds);

        return Task.CompletedTask;
    }

    private InspectedObject DescribeSelected(OpenObject openObject, UnitSystem units)
    {
        objects.SetParametersFound(openObject.Id);

        return reader.Describe(openObject, units);
    }

    private ObjectPreview CreatePreview(OpenObject openObject, GetPreviewRequest request)
    {
        if (openObject.Item is SampleImage image)
        {
            return image.CreatePreview(request.MaxWidthPixels ?? image.Width, request.MaxHeightPixels ?? image.Height);
        }

        var units = GetUnits(openObject, request.Units);

        if (openObject.Item.CreatePreview(units) is { } preview)
        {
            return preview;
        }

        if (openObject.Item.Shape is { } shape && (openObject.Document ?? revit.Session.Document) is { } document)
        {
            return new ShapePreview
            {
                ShapeKind = shape.Kind,
                DocumentId = document.Id,
                Path = openObject.Path,
                Points = shape.Points,
                Triangles = shape.Triangles,
                Lines = shape.Lines,
                Size = shape is { Kind: ShapeKind.BoundingBox, Points: [var minimum, var maximum] } ? CreateSize(minimum, maximum, units) : null
            };
        }

        throw new ContractException(new NotFoundError { MissingPart = openObject.Id });
    }

    private static QuantityValue[] CreateSize(ShapePoint minimum, ShapePoint maximum, ProjectUnits units)
    {
        double[] lengths = [maximum.XMillimeters - minimum.XMillimeters, maximum.YMillimeters - minimum.YMillimeters, maximum.ZMillimeters - minimum.ZMillimeters];

        return [.. lengths.Select(length => units.Convert(SampleQuantity.FromMillimeters(length)))];
    }

    private ProjectUnits GetUnits(OpenObject openObject, UnitSystem unitSystem)
    {
        return ProjectUnits.Select(unitSystem, openObject.Document ?? revit.Session.Document);
    }

    private InspectedMember ApplyDuration(InspectedMember member)
    {
        return member.ComputationMilliseconds is not null && revit.MemberDurations.TryGetValue(member.Name, out var duration) ? member with { ComputationMilliseconds = duration.TotalMilliseconds } : member;
    }

    private TimeSpan GetDuration(ReadMembersResult result)
    {
        return result.Objects.SelectMany(static item => item.Members).Aggregate(TimeSpan.Zero, (sum, member) => sum + GetDuration(member));
    }

    private TimeSpan GetDuration(InspectedMember member)
    {
        return member.ComputationMilliseconds is not null ? revit.MemberDurations.GetValueOrDefault(member.Name) : TimeSpan.Zero;
    }

    // The client receives the same data for an exception that the add-in doesn't catch
    private static LocalRpcException CreateReadingException()
    {
        const string message = "A managed exception was thrown by Revit or by one of its external applications.";

        return new LocalRpcException(message)
        {
            ErrorCode = (int)JsonRpcErrorCode.InvocationError,
            ErrorData = new CommonErrorData { TypeName = "Autodesk.Revit.Exceptions.InternalException", Message = message }
        };
    }

    private OpenObject GetObject(string id)
    {
        return objects.Get(id);
    }
}

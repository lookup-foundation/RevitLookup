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

using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Inspection.Actions;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Inspection.Previews;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Backend.Inspection;

/// <summary>
///     Represents the objects that one client reads.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="objects">The open objects of the client.</param>
/// <param name="finder">The finder of the objects.</param>
/// <param name="describer">The describer of the objects.</param>
/// <param name="memberReader">The reader of the members.</param>
/// <param name="memberInvoker">The invoker of the members.</param>
/// <param name="revitObjects">The objects of Revit.</param>
/// <param name="parameters">The parameters of the objects.</param>
/// <param name="previewReader">The reader of the drawings.</param>
/// <param name="actions">The commands of the objects.</param>
internal sealed class InspectionService<TDocument>(OpenObjects<TDocument> objects, ObjectFinder<TDocument> finder, ObjectDescriber<TDocument> describer, MemberReader<TDocument> memberReader, MemberInvoker<TDocument> memberInvoker, IRevitObjects<TDocument> revitObjects, ElementParameters<TDocument> parameters, PreviewReader<TDocument> previewReader, ObjectActions<TDocument> actions) : IInspection where TDocument : class
{
    /// <inheritdoc />
    public Task<InspectedObject> OpenAsync(OpenObjectRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync(batch => Open(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<DescribeObjectsResult> DescribeAsync(DescribeObjectsRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync(request.ObjectIds, batch => Describe(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>The result contains no deleted elements.</remarks>
    public Task<GetItemsResult> GetItemsAsync(GetItemsRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync([request.ObjectId], batch => GetItems(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>
    ///     <para>Before the first <see cref="DescribeAsync" /> or <see cref="OpenAsync" /> of an object of the type, the result has no extensions, and no member is disabled.</para>
    ///     <para>
    ///         The result contains the parameters of an element after <see cref="OpenAsync" /> or a <see cref="DescribeAsync" /> that requests only this element.
    ///         The result for a collection of the parameters of one element also contains them after <see cref="GetItemsAsync" />.
    ///     </para>
    /// </remarks>
    public Task<InspectedMembers> GetMembersAsync(GetMembersRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new InspectedMembers
        {
            ObjectId = request.ObjectId,
            Members =
            [
                ..objects.Catalog.GetMembers(objects.Registry.GetObjectType(request.ObjectId), request.Filter),
                ..objects.Registry.GetParameters(request.ObjectId)
            ]
        });
    }

    /// <inheritdoc />
    public Task<ReadMembersResult> ReadMembersAsync(ReadMembersRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync(request.ObjectIds, batch => memberReader.Read(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<InspectedMember> EvaluateAsync(EvaluateMemberRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync([request.ObjectId], batch => Evaluate(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<ObjectPreview> GetPreviewAsync(GetPreviewRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync([request.ObjectId], batch => GetPreview(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<ConvertNumberResult> ConvertAsync(ConvertNumberRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync([request.ObjectId], batch => Convert(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    /// <exception cref="ContractException">The object is deleted, the command isn't available, or Revit rejected it.</exception>
    /// <remarks>The step with the command also creates the response. A client repeats a request after a timeout, and a command of Revit that starts between two steps would run twice.</remarks>
    public Task<RunActionResult> RunActionAsync(RunActionRequest request, CancellationToken cancellationToken)
    {
        return objects.RunAsync([request.ObjectId], batch => RunAction(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task ReleaseAsync(ReleaseObjectsRequest request, CancellationToken cancellationToken)
    {
        objects.Registry.Release(request.ObjectIds);

        return Task.CompletedTask;
    }

    private IEnumerable<InspectedObject?> Open(OpenObjectRequest request, ObjectBatch<TDocument> batch)
    {
        foreach (var foundSource in finder.Find(request.Path, request.DocumentId, batch))
        {
            var source = foundSource is null ? null : objects.Converter.StoreItems(foundSource);
            yield return source is null ? null : DescribeSelectedObject(batch.Add(source), source, request.Units);
        }
    }

    private IEnumerable<DescribeObjectsResult?> Describe(DescribeObjectsRequest request, ObjectBatch<TDocument> batch)
    {
        var descriptions = new List<InspectedObject>(request.ObjectIds.Count);

        foreach (var objectId in request.ObjectIds)
        {
            var source = batch.Resolve(objectId);

            descriptions.Add(request.ObjectIds.Count == 1 ? DescribeSelectedObject(objectId, source, request.Units) : describer.DescribeValue(objectId, source, request.Units));
            yield return null;
        }

        yield return new DescribeObjectsResult { Objects = descriptions };
    }

    private IEnumerable<GetItemsResult?> GetItems(GetItemsRequest request, ObjectBatch<TDocument> batch)
    {
        var source = batch.Resolve(request.ObjectId);

        // A change of the model between two time slices invalidates an open enumerator
        var items = objects.Converter.GetItems(source).ToList();
        objects.Registry.ReleaseItems(request.ObjectId);
        var objectIds = new List<string>(items.Count);

        foreach (var item in objects.CreateItems(items, source))
        {
            if (revitObjects.IsValid(item.Value))
            {
                objectIds.Add(batch.Add(item));
            }

            yield return null;
        }

        FindParameters(request.ObjectId, source);

        yield return new GetItemsResult { ObjectIds = objectIds, AreVariants = source.Value is IVariant };
    }

    private IEnumerable<InspectedMember?> Evaluate(EvaluateMemberRequest request, ObjectBatch<TDocument> batch)
    {
        yield return memberInvoker.Invoke(request, batch);
    }

    private IEnumerable<ObjectPreview?> GetPreview(GetPreviewRequest request, ObjectBatch<TDocument> batch)
    {
        var source = batch.Resolve(request.ObjectId);
        var descriptor = objects.Composer.ReadObject(source.Value, source.Document).Descriptor;

        yield return previewReader.Read(descriptor, source, request) ?? throw new ContractException(new NotFoundError { MissingPart = request.ObjectId });
    }

    private IEnumerable<ConvertNumberResult?> Convert(ConvertNumberRequest request, ObjectBatch<TDocument> batch)
    {
        yield return objects.Converter.ConvertNumber(request.Value, batch.Resolve(request.ObjectId).Document, request.Units);
    }

    private IEnumerable<RunActionResult?> RunAction(RunActionRequest request, ObjectBatch<TDocument> batch)
    {
        var source = batch.Resolve(request.ObjectId);
        var results = actions.Run(request.ActionId, source);

        yield return new RunActionResult { ObjectIds = [..results.Select(result => batch.Add(new InspectedSource<TDocument>(result, source.Document, source.Path)))] };
    }

    private InspectedObject DescribeSelectedObject(string objectId, InspectedSource<TDocument> source, QuantityUnitSystem units)
    {
        FindParameters(objectId, source);

        return describer.DescribeValue(objectId, source, units) with { Actions = actions.GetActions(source) };
    }

    private void FindParameters(string objectId, InspectedSource<TDocument> source)
    {
        objects.Registry.SetParameters(objectId, parameters.GetParameters(source.Value).Select(parameter => parameters.Describe(parameter, source.Value)).ToArray());
    }
}

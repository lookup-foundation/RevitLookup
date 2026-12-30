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
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Backend.Inspection;

/// <summary>
///     Represents the objects that one client reads.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal sealed class RevitInspection<TDocument> : IInspection, IDisposable where TDocument : class
{
    private readonly MemberReader<TDocument> _memberReader;
    private readonly IRevitModel<TDocument> _model;
    private readonly OpenObjects<TDocument> _objects;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitInspection{TDocument}" /> class.
    /// </summary>
    /// <param name="objects">The open objects of the client. The inspection disposes them.</param>
    /// <param name="timeProvider">The clock of the time limits.</param>
    public RevitInspection(OpenObjects<TDocument> objects, TimeProvider timeProvider)
    {
        _objects = objects;
        _model = objects.Model;
        _memberReader = new MemberReader<TDocument>(objects.Model, objects.Composer, objects.Registry, objects.Catalog, timeProvider);
    }

    /// <inheritdoc />
    public Task<InspectedObject> OpenAsync(OpenObjectRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(batch => Open(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<DescribeObjectsResult> DescribeAsync(DescribeObjectsRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(request.ObjectIds, _ => Describe(request), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>The result contains no deleted elements.</remarks>
    public Task<GetItemsResult> GetItemsAsync(GetItemsRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync([request.ObjectId], batch => GetItems(request, batch), cancellationToken);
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
                .._objects.Catalog.GetMembers(_objects.Registry.GetObjectType(request.ObjectId), request.Filter),
                .._objects.Registry.GetParameters(request.ObjectId)
            ]
        });
    }

    /// <inheritdoc />
    public Task<ReadMembersResult> ReadAsync(ReadMembersRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(request.ObjectIds, batch => _memberReader.Read(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<InspectedMember> EvaluateAsync(EvaluateMemberRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync([request.ObjectId], batch => Evaluate(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<ObjectPreview> GetPreviewAsync(GetPreviewRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync([request.ObjectId], _ => GetPreview(request), cancellationToken);
    }

    /// <inheritdoc />
    public Task<ConvertNumberResult> ConvertAsync(ConvertNumberRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync([request.ObjectId], _ => Convert(request), cancellationToken);
    }

    /// <inheritdoc />
    public Task ReleaseAsync(ReleaseObjectsRequest request, CancellationToken cancellationToken)
    {
        _objects.Registry.Release(request.ObjectIds);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    /// <remarks>The inspection releases every object.</remarks>
    public void Dispose()
    {
        _objects.Dispose();
    }

    private IEnumerable<InspectedObject?> Open(OpenObjectRequest request, ObjectBatch<TDocument> batch)
    {
        foreach (var foundSource in _objects.Find(request.Path, request.DocumentId))
        {
            // The first request of the items returns the ones that the description counts
            var source = foundSource is null ? null : _objects.Converter.StoreItems(foundSource);
            yield return source is null ? null : DescribeSelectedObject(batch.Add(source), source, request.Units);
        }
    }

    private IEnumerable<DescribeObjectsResult?> Describe(DescribeObjectsRequest request)
    {
        var objects = new List<InspectedObject>(request.ObjectIds.Count);

        foreach (var objectId in request.ObjectIds)
        {
            var source = _objects.Registry.Resolve(objectId);

            // A person selects one object, and a list describes several ones
            objects.Add(request.ObjectIds.Count == 1 ? DescribeSelectedObject(objectId, source, request.Units) : _objects.DescribeValue(objectId, source, request.Units));
            yield return null;
        }

        yield return new DescribeObjectsResult { Objects = objects };
    }

    private IEnumerable<GetItemsResult?> GetItems(GetItemsRequest request, ObjectBatch<TDocument> batch)
    {
        var source = _objects.Registry.Resolve(request.ObjectId);

        // A change of the model between two portions invalidates an open enumerator
        var items = _objects.Converter.GetItems(source).ToList();
        _objects.Registry.ReleaseItems(request.ObjectId);
        var objectIds = new List<string>(items.Count);

        for (var i = 0; i < items.Count; i++)
        {
            _model.EnsureExists(source);
            var item = _objects.CreateItem(items[i], source, i);

            if (_model.IsValid(item.Value))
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
        yield return _memberReader.Evaluate(request, batch);
    }

    private IEnumerable<ObjectPreview?> GetPreview(GetPreviewRequest request)
    {
        var source = _objects.Registry.Resolve(request.ObjectId);
        var descriptor = _objects.Composer.ReadObject(source.Value, source.Document).Descriptor;

        yield return _model.ReadPreview(descriptor, source, request) ?? throw new ContractException(new NotFoundError { MissingPart = request.ObjectId });
    }

    private IEnumerable<ConvertNumberResult?> Convert(ConvertNumberRequest request)
    {
        yield return _model.ConvertNumber(request.Value, _objects.Registry.Resolve(request.ObjectId).Document, request.Units);
    }

    private InspectedObject DescribeSelectedObject(string objectId, InspectedSource<TDocument> source, UnitSystem units)
    {
        FindParameters(objectId, source);

        return _objects.DescribeValue(objectId, source, units) with { Actions = _model.GetActions(source.Value, source.Document) };
    }

    private void FindParameters(string objectId, InspectedSource<TDocument> source)
    {
        _objects.Registry.SetParameters(objectId, _model.GetParameters(source.Value).Select(parameter => _model.DescribeParameter(parameter, source.Value)).ToArray());
    }
}

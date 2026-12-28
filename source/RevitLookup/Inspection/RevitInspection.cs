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
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Inspection.Members;
using RevitLookup.Inspection.Objects;
using RevitLookup.Inspection.Values;

namespace RevitLookup.Inspection;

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
        return _objects.RunAsync(_ => Describe(request), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>The result contains no deleted elements.</remarks>
    public Task<GetItemsResult> GetItemsAsync(GetItemsRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(batch => GetItems(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>Before the first <see cref="DescribeAsync" /> or <see cref="OpenAsync" /> of an object of the type, the result has no extensions, and no member is disabled.</remarks>
    public Task<InspectedMembers> GetMembersAsync(GetMembersRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new InspectedMembers
        {
            ObjectId = request.ObjectId,
            Members = _objects.Catalog.GetMembers(_objects.Registry.GetObjectType(request.ObjectId), request.Filter)
        });
    }

    /// <inheritdoc />
    public Task<ReadMembersResult> ReadAsync(ReadMembersRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(batch => _memberReader.Read(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<InspectedMember> EvaluateAsync(EvaluateMemberRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(batch => Evaluate(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<ObjectPreview> GetPreviewAsync(GetPreviewRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(_ => GetPreview(request), cancellationToken);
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
        foreach (var source in _objects.Find(request.Path, request.DocumentId))
        {
            yield return source is null ? null : DescribeSelectedObject(batch.Add(source), source);
        }
    }

    private IEnumerable<DescribeObjectsResult?> Describe(DescribeObjectsRequest request)
    {
        var objects = new List<InspectedObject>(request.ObjectIds.Count);

        foreach (var objectId in request.ObjectIds)
        {
            var source = _objects.Registry.Resolve(objectId);

            // A person selects one object, and a list describes several ones
            objects.Add(request.ObjectIds.Count == 1 ? DescribeSelectedObject(objectId, source) : _objects.Describe(objectId, source));
            yield return null;
        }

        yield return new DescribeObjectsResult { Objects = objects };
    }

    private IEnumerable<GetItemsResult?> GetItems(GetItemsRequest request, ObjectBatch<TDocument> batch)
    {
        var source = _objects.Registry.Resolve(request.ObjectId);

        // A change of the model between two portions invalidates an open enumerator
        var items = source.Items ?? [.._objects.Converter.GetItems(source)];
        var objectIds = new List<string>(items.Count);

        for (var i = 0; i < items.Count; i++)
        {
            _model.EnsureExists(source);
            var item = CreateItem(items[i], source, i);

            if (_model.IsValid(item.Value))
            {
                objectIds.Add(batch.Add(item));
            }

            yield return null;
        }

        yield return new GetItemsResult { ObjectIds = objectIds };
    }

    private IEnumerable<InspectedMember?> Evaluate(EvaluateMemberRequest request, ObjectBatch<TDocument> batch)
    {
        yield return _memberReader.Evaluate(request, batch);
    }

    private IEnumerable<ObjectPreview?> GetPreview(GetPreviewRequest request)
    {
        var source = _objects.Registry.Resolve(request.ObjectId);
        var descriptor = _objects.Composer.ReadObject(source.Value, source.Document).Descriptor;
        var preview = source.Document is null ? null : _model.ReadPreview(descriptor, source.Document);

        yield return preview ?? throw new ContractException(new NotFoundError { MissingPart = request.ObjectId });
    }

    private InspectedSource<TDocument> CreateItem(object? item, InspectedSource<TDocument> collection, int index)
    {
        var variant = item as IVariant;
        var value = variant is null ? item : variant.Value;

        return new InspectedSource<TDocument>(value ?? _objects.NullItem, collection.Document, $"{collection.Path}[{ValueText.Format(index)}]")
        {
            Description = variant?.Description,
            IsRedirectable = true
        };
    }

    private InspectedObject DescribeSelectedObject(string objectId, InspectedSource<TDocument> source)
    {
        return _objects.Describe(objectId, source) with { Actions = _model.GetActions(source.Value, source.Document) };
    }
}

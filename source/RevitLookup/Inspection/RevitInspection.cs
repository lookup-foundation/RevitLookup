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
using RevitLookup.Inspection.Paths;
using RevitLookup.Inspection.Values;
using RevitLookup.Threading;

namespace RevitLookup.Inspection;

/// <summary>
///     Represents the objects that one client reads.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal sealed class RevitInspection<TDocument> : IInspection, IDisposable where TDocument : class
{
    private readonly MemberCatalog _catalog = new();
    private readonly ObjectComposer<TDocument> _composer;
    private readonly ValueConverter<TDocument> _converter;
    private readonly MemberReader<TDocument> _memberReader;
    private readonly IRevitModel<TDocument> _model;
    private readonly object _nullItem = new();
    private readonly RevitQueue _queue;
    private readonly ObjectRegistry<TDocument> _registry;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitInspection{TDocument}" /> class.
    /// </summary>
    /// <param name="queue">The queue of the Revit thread.</param>
    /// <param name="model">The model that finds the objects.</param>
    /// <param name="timeProvider">The clock of the time limits.</param>
    public RevitInspection(RevitQueue queue, IRevitModel<TDocument> model, TimeProvider timeProvider)
    {
        _queue = queue;
        _model = model;
        _composer = new ObjectComposer<TDocument>(model.Descriptors);
        _converter = new ValueConverter<TDocument>(model, _composer);
        _registry = new ObjectRegistry<TDocument>(model, _composer);
        _memberReader = new MemberReader<TDocument>(model, _composer, _registry, _catalog, timeProvider);
        _model.DocumentClosed += OnModelDocumentClosed;
    }

    /// <summary>
    ///     Gets the number of objects that the client didn't release.
    /// </summary>
    internal int OpenObjectCount => _registry.Count;

    /// <inheritdoc />
    public Task<InspectedObject> OpenAsync(OpenObjectRequest request, CancellationToken cancellationToken)
    {
        return RunAsync(batch => Open(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<DescribeObjectsResult> DescribeAsync(DescribeObjectsRequest request, CancellationToken cancellationToken)
    {
        return RunAsync(_ => Describe(request), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>The result contains no deleted elements.</remarks>
    public Task<GetItemsResult> GetItemsAsync(GetItemsRequest request, CancellationToken cancellationToken)
    {
        return RunAsync(batch => GetItems(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>Before the first <see cref="DescribeAsync" /> or <see cref="OpenAsync" /> of an object of the type, the result has no extensions, and no member is disabled.</remarks>
    public Task<InspectedMembers> GetMembersAsync(GetMembersRequest request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new InspectedMembers
        {
            ObjectId = request.ObjectId,
            Members = _catalog.GetMembers(_registry.GetObjectType(request.ObjectId), request.Filter)
        });
    }

    /// <inheritdoc />
    public Task<ReadMembersResult> ReadAsync(ReadMembersRequest request, CancellationToken cancellationToken)
    {
        return RunAsync(batch => _memberReader.Read(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<InspectedMember> EvaluateAsync(EvaluateMemberRequest request, CancellationToken cancellationToken)
    {
        return RunAsync(batch => Evaluate(request, batch), cancellationToken);
    }

    /// <inheritdoc />
    public Task<ObjectPreview> GetPreviewAsync(GetPreviewRequest request, CancellationToken cancellationToken)
    {
        return RunAsync(_ => GetPreview(request), cancellationToken);
    }

    /// <inheritdoc />
    public Task ReleaseAsync(ReleaseObjectsRequest request, CancellationToken cancellationToken)
    {
        _registry.Release(request.ObjectIds);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    /// <remarks>The inspection releases every object.</remarks>
    public void Dispose()
    {
        _model.DocumentClosed -= OnModelDocumentClosed;
        _registry.Dispose();
    }

    private void OnModelDocumentClosed(object? sender, EventArgs eventArgs)
    {
        _registry.ReleaseClosedDocuments();
    }

    private async Task<TResult> RunAsync<TResult>(Func<ObjectBatch<TDocument>, IEnumerable<TResult?>> createSteps, CancellationToken cancellationToken) where TResult : class
    {
        var batch = new ObjectBatch<TDocument>(_registry);

        try
        {
            return await _queue.RunAsync(createSteps.Invoke(batch), cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            batch.Release();
            throw;
        }
    }

    private IEnumerable<InspectedObject?> Open(OpenObjectRequest request, ObjectBatch<TDocument> batch)
    {
        var steps = PathStep.Parse(request.Path);
        var document = request.DocumentId is { } documentId
            ? _model.FindDocument(documentId) ?? throw new ContractException(new DocumentClosedError())
            : _model.ActiveDocument;

        var start = steps[0] is MemberStep { Name: var name } ? _model.FindPathStart(name, document) : null;

        if (start is null)
        {
            throw new ContractException(new NotFoundError { MissingPart = steps[0].ToString() });
        }

        var source = new InspectedSource<TDocument>(start, _model.GetDocument(start) ?? document, _model.GetPathStart(start) ?? steps[0].ToString());
        var reader = new PathReader<TDocument>(_model, _composer, new MemberList<TDocument>(_composer, source), [..steps.Skip(1)]);

        while (reader.ReadNext())
        {
            yield return null;
            _model.EnsureExists(source);
        }

        if (reader.MissingStep is { } missingStep)
        {
            throw new ContractException(new NotFoundError { MissingPart = missingStep.ToString() });
        }

        yield return null;
        yield return DescribeSelectedObject(batch.Add(reader.Source), reader.Source);
    }

    private IEnumerable<DescribeObjectsResult?> Describe(DescribeObjectsRequest request)
    {
        var objects = new List<InspectedObject>(request.ObjectIds.Count);

        foreach (var objectId in request.ObjectIds)
        {
            var source = _registry.Resolve(objectId);

            // A person selects one object, and a list describes several ones
            objects.Add(request.ObjectIds.Count == 1 ? DescribeSelectedObject(objectId, source) : DescribeObject(objectId, source));
            yield return null;
        }

        yield return new DescribeObjectsResult { Objects = objects };
    }

    private IEnumerable<GetItemsResult?> GetItems(GetItemsRequest request, ObjectBatch<TDocument> batch)
    {
        var source = _registry.Resolve(request.ObjectId);

        // A change of the model between two portions invalidates an open enumerator
        var items = source.Items ?? [.._converter.GetItems(source)];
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
        var source = _registry.Resolve(request.ObjectId);
        var descriptor = _composer.ReadObject(source.Value, source.Document).Descriptor;
        var preview = source.Document is null ? null : _model.ReadPreview(descriptor, source.Document);

        yield return preview ?? throw new ContractException(new NotFoundError { MissingPart = request.ObjectId });
    }

    private InspectedSource<TDocument> CreateItem(object? item, InspectedSource<TDocument> collection, int index)
    {
        var variant = item as IVariant;
        var value = variant is null ? item : variant.Value;

        return new InspectedSource<TDocument>(value ?? _nullItem, collection.Document, $"{collection.Path}[{ValueText.Format(index)}]")
        {
            Description = variant?.Description,
            IsRedirectable = true
        };
    }

    private InspectedObject DescribeSelectedObject(string objectId, InspectedSource<TDocument> source)
    {
        return DescribeObject(objectId, source) with { Actions = _model.GetActions(source.Value, source.Document) };
    }

    private InspectedObject DescribeObject(string objectId, InspectedSource<TDocument> source)
    {
        var type = ObjectType.FromValue(source.Value);
        var decomposedObject = _composer.ReadObject(source.Value, source.Document);

        if (!_catalog.Contains(type))
        {
            _catalog.Add(type, _composer.ListMembers(source.Value, source.Document, MemberCatalog.CompleteFilter));
        }

        var description = new InspectedObject
        {
            ObjectId = objectId,
            Path = source.Path,
            Name = source.Value == _nullItem ? ValueText.Null : _converter.GetText(decomposedObject, int.MaxValue),
            Description = decomposedObject.Description ?? source.Description,
            Type = type.Type.ToString(),
            BaseTypes = [..type.GetHierarchy().Skip(1).Select(static baseType => baseType.ToString())],
            PreviewKind = _model.GetPreviewKind(decomposedObject.Descriptor),
            Actions = []
        };

        if (_model.GetElementId(source.Value) is not { } elementId || source.Document is null)
        {
            return description;
        }

        var elementName = _model.GetElementName(source.Value);

        return description with
        {
            Name = elementName.Length > 0 ? elementName : decomposedObject.TypeName,
            Description = ValueText.Format(elementId),
            Element = new ElementReference { DocumentId = _model.GetDocumentId(source.Document), ElementId = elementId }
        };
    }
}

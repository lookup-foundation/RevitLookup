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
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Backend.Inspection.Objects;

/// <summary>
///     Represents the objects that one client opens through all contracts of its connection.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal sealed class OpenObjects<TDocument> : IDisposable where TDocument : class
{
    private readonly IRevitDocuments<TDocument> _documents;
    private readonly ObjectPaths<TDocument> _paths;
    private readonly RevitQueue _queue;

    /// <summary>
    ///     Initializes a new instance of the <see cref="OpenObjects{TDocument}" /> class.
    /// </summary>
    /// <param name="queue">The queue of the Revit thread.</param>
    /// <param name="documents">The documents of Revit.</param>
    /// <param name="paths">The paths of the objects.</param>
    /// <param name="composer">The reader of the objects.</param>
    /// <param name="converter">The converter of the values.</param>
    /// <param name="registry">The objects with the identifiers that the client received.</param>
    /// <param name="catalog">The members of the types that the client opened.</param>
    public OpenObjects(RevitQueue queue, IRevitDocuments<TDocument> documents, ObjectPaths<TDocument> paths, ObjectComposer<TDocument> composer, ValueConverter<TDocument> converter, ObjectRegistry<TDocument> registry, MemberCatalog catalog)
    {
        _queue = queue;
        _documents = documents;
        _paths = paths;
        Composer = composer;
        Converter = converter;
        Registry = registry;
        Catalog = catalog;
        _documents.DocumentClosed += OnDocumentsDocumentClosed;
    }

    /// <summary>
    ///     Gets the object that replaces <see langword="null" /> in a collection.
    /// </summary>
    public object NullItem { get; } = new();

    /// <summary>
    ///     Gets the reader of the objects.
    /// </summary>
    public ObjectComposer<TDocument> Composer { get; }

    /// <summary>
    ///     Gets the converter of the values.
    /// </summary>
    public ValueConverter<TDocument> Converter { get; }

    /// <summary>
    ///     Gets the objects with the identifiers that the client received.
    /// </summary>
    public ObjectRegistry<TDocument> Registry { get; }

    /// <summary>
    ///     Gets the members of the types that the client opened.
    /// </summary>
    public MemberCatalog Catalog { get; }

    /// <summary>
    ///     Runs a request on the Revit thread.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="createSteps">The function that creates the steps of the request. It receives the batch that finds the objects of the request and opens the objects of the response.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the response.
    /// </returns>
    /// <remarks>A request without a response releases the objects of its batch.</remarks>
    public Task<TResult> RunAsync<TResult>(Func<ObjectBatch<TDocument>, IEnumerable<TResult?>> createSteps, CancellationToken cancellationToken) where TResult : class
    {
        return RunAsync([], createSteps, _queue.RunAsync, cancellationToken);
    }

    /// <summary>
    ///     Runs a request with open objects on the Revit thread.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="objectIds">The identifiers in the request.</param>
    /// <param name="createSteps">The function that creates the steps of the request. It receives the batch that finds the objects of the request and opens the objects of the response.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the response.
    /// </returns>
    /// <exception cref="ContractException">The model doesn't contain an object of the request. The error names all deleted objects of the request.</exception>
    /// <remarks>A request without a response releases the objects of its batch.</remarks>
    public Task<TResult> RunAsync<TResult>(IReadOnlyList<string> objectIds, Func<ObjectBatch<TDocument>, IEnumerable<TResult?>> createSteps, CancellationToken cancellationToken) where TResult : class
    {
        return RunAsync(objectIds, createSteps, _queue.RunAsync, cancellationToken);
    }

    /// <summary>
    ///     Runs a request on the Revit thread before the waiting ones.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="createSteps">The function that creates the steps of the request. It receives the batch that opens the objects of the response.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the response.
    /// </returns>
    /// <remarks>The method opens the objects that a person selects in Revit. The window cancels the waiting requests about the previous objects.</remarks>
    public Task<TResult> RunFirstAsync<TResult>(Func<ObjectBatch<TDocument>, IEnumerable<TResult?>> createSteps, CancellationToken cancellationToken) where TResult : class
    {
        return RunAsync([], createSteps, _queue.RunFirstAsync, cancellationToken);
    }

    /// <summary>
    ///     Runs a script on the Revit thread.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="createSteps">The function that creates the steps of the script. It receives the batch that opens the objects of the response.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the response.
    /// </returns>
    /// <remarks>The other requests receive the script as the reason for their wait.</remarks>
    public Task<TResult> RunScriptAsync<TResult>(Func<ObjectBatch<TDocument>, IEnumerable<TResult?>> createSteps, CancellationToken cancellationToken) where TResult : class
    {
        return RunAsync([], createSteps, _queue.RunScriptAsync, cancellationToken);
    }

    /// <summary>
    ///     Creates the batch of a request.
    /// </summary>
    /// <returns>The batch without objects.</returns>
    public ObjectBatch<TDocument> CreateBatch()
    {
        return new ObjectBatch<TDocument>(Registry, _documents);
    }

    /// <summary>
    ///     Creates the source of an element.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <param name="document">The document of the element.</param>
    /// <returns>The element with the path that opens it.</returns>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    public InspectedSource<TDocument> CreateSource(object element, TDocument document)
    {
        return new InspectedSource<TDocument>(element, document, _paths.GetStart(element)!);
    }

    /// <summary>
    ///     Creates the sources of the items of a collection.
    /// </summary>
    /// <param name="items">All items or the first ones.</param>
    /// <param name="collection">The collection.</param>
    /// <returns>The items with the paths that open them.</returns>
    public IEnumerable<InspectedSource<TDocument>> CreateItems(IEnumerable<object?> items, InspectedSource<TDocument> collection)
    {
        var steps = ItemPathSteps.Create(collection.Value);

        return items.Select((item, index) => CreateItem(item, collection, steps.Format(index)));
    }

    private InspectedSource<TDocument> CreateItem(object? item, InspectedSource<TDocument> collection, string step)
    {
        var variant = item as IVariant;
        var value = variant is null ? item : variant.Value;

        return new InspectedSource<TDocument>(value ?? NullItem, collection.Document, $"{collection.Path}{step}")
        {
            Key = variant?.Description is { } name ? InspectionPath.FormatKey(name)[1..^1] : null,
            Description = variant?.Description,
            Exception = variant?.Exception,
            IsRedirectable = true
        };
    }

    private async Task<TResult> RunAsync<TResult>(IReadOnlyList<string> objectIds, Func<ObjectBatch<TDocument>, IEnumerable<TResult?>> createSteps, Func<IEnumerable<TResult?>, CancellationToken, Task<TResult>> run, CancellationToken cancellationToken) where TResult : class
    {
        var batch = CreateBatch();

        try
        {
            return await run.Invoke(CreateSteps(), cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            batch.Release();
            throw;
        }

        // The function can read the model before it returns the first step, so the Revit thread calls it
        IEnumerable<TResult?> CreateSteps()
        {
            using var steps = Run(() => createSteps.Invoke(batch).GetEnumerator());
            var moveNext = steps.MoveNext;

            while (Run(moveNext))
            {
                yield return steps.Current;
            }
        }

        TStep Run<TStep>(Func<TStep> step)
        {
            try
            {
                batch.EnsureExists();

                return step.Invoke();
            }
            catch (ContractException exception) when (exception.Error is ObjectDeletedError)
            {
                throw new ContractException(new ObjectDeletedError { ObjectIds = Registry.FindDeleted(objectIds) });
            }
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _documents.DocumentClosed -= OnDocumentsDocumentClosed;
    }

    private void OnDocumentsDocumentClosed(object? sender, EventArgs eventArgs)
    {
        Registry.ReleaseClosedDocuments();
    }
}

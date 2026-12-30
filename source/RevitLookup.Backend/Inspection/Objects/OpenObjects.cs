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

using System.Collections;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Inspection.Members;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using UnitSystem = RevitLookup.Contracts.Inspection.UnitSystem;

namespace RevitLookup.Backend.Inspection.Objects;

/// <summary>
///     Represents the objects that one client opens through all contracts of its connection.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal sealed class OpenObjects<TDocument> : IDisposable where TDocument : class
{
    private const string SelectionStart = "Selection";

    private readonly RevitQueue _queue;
    private readonly IRevitSelection<TDocument>? _selection;

    /// <summary>
    ///     Initializes a new instance of the <see cref="OpenObjects{TDocument}" /> class.
    /// </summary>
    /// <param name="queue">The queue of the Revit thread.</param>
    /// <param name="model">The model that finds the objects.</param>
    /// <param name="selection">The selection in the window of Revit, or <see langword="null" /> if no path starts with it.</param>
    /// <param name="wait">The function that blocks the thread before the reading of a member, or <see langword="null" /> for no wait. <see cref="ObjectComposer{TDocument}" /> describes it.</param>
    public OpenObjects(RevitQueue queue, IRevitModel<TDocument> model, IRevitSelection<TDocument>? selection = null, Func<string, TimeSpan>? wait = null)
    {
        _queue = queue;
        _selection = selection;
        Model = model;
        Composer = new ObjectComposer<TDocument>(model.Descriptors, wait);
        Converter = new ValueConverter<TDocument>(model, Composer);
        Registry = new ObjectRegistry<TDocument>(model, Composer);
        Catalog = new MemberCatalog(new ArgumentParser<TDocument>(model).GetKind);
        Model.DocumentClosed += OnModelDocumentClosed;
    }

    /// <summary>
    ///     Gets the object that replaces <see langword="null" /> in a collection.
    /// </summary>
    public object NullItem { get; } = new();

    /// <summary>
    ///     Gets the model that finds the objects.
    /// </summary>
    public IRevitModel<TDocument> Model { get; }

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
    /// <param name="createSteps">The function that creates the steps of the request. It receives the batch that opens the objects of the response.</param>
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
    /// <param name="createSteps">The function that creates the steps of the request. It receives the batch that opens the objects of the response.</param>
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
    ///     Finds the object at a path.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="documentId">The identifier of the document, or <see langword="null" /> for the active document.</param>
    /// <returns>The steps of the request. The last step returns the object.</returns>
    /// <exception cref="ContractException">A part of the path has no object, or the document is closed.</exception>
    public IEnumerable<InspectedSource<TDocument>?> Find(string path, string? documentId)
    {
        var steps = PathStep.Parse(path);
        var document = documentId is null
            ? Model.ActiveDocument
            : Model.FindDocument(documentId) ?? throw new ContractException(new DocumentClosedError());

        // The path of an element in a linked document starts in the document with the link
        if (document is not null && Model.GetPathStart(document) is { } documentPath && path.StartsWith($"{documentPath}.", StringComparison.Ordinal))
        {
            document = Model.GetHostDocument(document);
        }

        var (start, name, nameLength) = FindStart(steps, document);
        var source = new InspectedSource<TDocument>(start, Model.GetDocument(start) ?? document, Model.GetPathStart(start) ?? name);
        var reader = new PathReader<TDocument>(Model, Composer, new MemberList<TDocument>(Composer, source), [..steps.Skip(nameLength)]);

        while (reader.ReadNext())
        {
            yield return null;
            Model.EnsureExists(source);
        }

        if (reader.MissingStep is { } missingStep)
        {
            yield return ReferenceEquals(missingStep, steps[^1]) && FindFailedVariant(reader.Owner, missingStep) is { } variant
                ? variant
                : throw new ContractException(new NotFoundError { MissingPart = missingStep.ToString() });
            yield break;
        }

        yield return null;
        yield return reader.Source;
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
        return new InspectedSource<TDocument>(element, document, Model.GetPathStart(element)!);
    }

    /// <summary>
    ///     Creates the sources of the items of a collection.
    /// </summary>
    /// <param name="items">All items or the first ones.</param>
    /// <param name="collection">The collection.</param>
    /// <returns>The items with the paths that open them.</returns>
    public IEnumerable<InspectedSource<TDocument>> CreateItems(IEnumerable<object?> items, InspectedSource<TDocument> collection)
    {
        var steps = ItemSteps.Create(collection.Value);

        return items.Select((item, index) => CreateItem(item, collection, steps.Format(index)));
    }

    /// <summary>
    ///     Describes an open object without its value.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="source">The object.</param>
    /// <returns>The description without the commands of the object.</returns>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    public InspectedObject Describe(string objectId, InspectedSource<TDocument> source)
    {
        return Describe(objectId, source, UnitSystem.Project, hasValue: false);
    }

    /// <summary>
    ///     Describes an open object and its value.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="source">The object.</param>
    /// <param name="units">The units of the quantities.</param>
    /// <returns>The description without the commands of the object.</returns>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    public InspectedObject DescribeValue(string objectId, InspectedSource<TDocument> source, UnitSystem units)
    {
        return Describe(objectId, source, units, hasValue: true);
    }

    private InspectedObject Describe(string objectId, InspectedSource<TDocument> source, UnitSystem units, bool hasValue)
    {
        var type = source.Type;
        var decomposedObject = Composer.ReadObject(source.Value, source.Document);
        var exception = source.Exception?.ToMemberException();

        if (!Catalog.Contains(type))
        {
            Catalog.Add(type, Composer.ListMembers(source.Value, source.Document, MemberCatalog.CompleteFilter));
        }

        var quantity = Model.ConvertQuantity(decomposedObject.Descriptor, source.Document, units);
        var dictionaryItem = DictionaryItem.Create(source.Value);
        var value = hasValue && exception is null ? ConvertValue(objectId, source, decomposedObject, dictionaryItem, units) : null;
        var description = new InspectedObject
        {
            ObjectId = objectId,
            Path = source.Path,
            Name = exception is not null ? TypeName.Shorten(exception.Type) : source.Value == NullItem ? ValueText.Null : Converter.GetText(decomposedObject, type, int.MaxValue),
            Key = dictionaryItem is null ? source.Key : Converter.FormatKey(dictionaryItem.Key, source.Document, units),
            Description = ValueText.Join(decomposedObject.Description ?? source.Description, quantity?.Text),
            Value = value,
            Exception = exception,
            Summary = Model.GetSummary(decomposedObject.Descriptor),
            Type = type.VisibleType.ToString(),
            BaseTypes = [..new ObjectType(type.VisibleType, IsStatic: false).GetHierarchy().Skip(1).Select(static baseType => baseType.ToString())],
            ItemCount = dictionaryItem is null && value is CollectionValue collection ? collection.ItemCount : CountItems(source, decomposedObject.Descriptor),
            PreviewKind = Model.GetPreviewKind(decomposedObject.Descriptor),
            Actions = []
        };

        if (Model.GetElementId(source.Value) is not { } elementId || source.Document is null)
        {
            return description;
        }

        var elementName = Model.GetElementName(source.Value);

        return description with
        {
            Name = elementName.Length > 0 ? elementName : decomposedObject.TypeName,
            Description = ValueText.Format(elementId),
            Element = new ElementReference { DocumentId = Model.GetDocumentId(source.Document), ElementId = elementId }
        };
    }

    /// <summary>
    ///     Finds the variant that a step selects if the variant has an exception.
    /// </summary>
    private InspectedSource<TDocument>? FindFailedVariant(InspectedSource<TDocument> collection, PathStep step)
    {
        var steps = ItemSteps.Create(collection.Value);

        return step is ItemStep itemStep && steps.FindIndex(itemStep) is { } index && ((IEnumerable<IVariant>)collection.Value).ElementAt(index) is { Exception: not null } variant
            ? CreateItem(variant, collection, steps.Format(index))
            : null;
    }

    private InspectedSource<TDocument> CreateItem(object? item, InspectedSource<TDocument> collection, string step)
    {
        var variant = item as IVariant;
        var value = variant is null ? item : variant.Value;

        return new InspectedSource<TDocument>(value ?? NullItem, collection.Document, $"{collection.Path}{step}")
        {
            Key = variant?.Description is { } name ? ItemStep.FormatKey(name)[1..^1] : null,
            Description = variant?.Description,
            Exception = variant?.Exception,
            IsRedirectable = true
        };
    }

    private InspectedValue ConvertValue(string objectId, InspectedSource<TDocument> source, DecomposedObject decomposedObject, DictionaryItem? dictionaryItem, UnitSystem units)
    {
        if (source.Value == NullItem || dictionaryItem is { Value: null })
        {
            return new NullValue { Shape = NullShape.Object, Text = ValueText.Null };
        }

        if (dictionaryItem is null)
        {
            return Converter.Convert(objectId, ObjectComposer<TDocument>.CreateValue(decomposedObject), source, units);
        }

        var value = Composer.ReadValue(dictionaryItem.Value, source.Document);

        return Converter.Convert(objectId, value, new InspectedSource<TDocument>(value.RawValue!, source.Document, source.Path), units);
    }

    private static int? CountItems(InspectedSource<TDocument> source, Descriptor? descriptor)
    {
        if (source.Items is not null || descriptor is not IDescriptorEnumerator)
        {
            return source.Items?.Count;
        }

        try
        {
            return source.Value is ICollection collection ? collection.Count : ValueConverter<TDocument>.GetItems(descriptor).Count();
        }
        catch (Exception)
        {
            // The request of the items returns the exception
            return null;
        }
    }

    private async Task<TResult> RunAsync<TResult>(IReadOnlyList<string> objectIds, Func<ObjectBatch<TDocument>, IEnumerable<TResult?>> createSteps, Func<IEnumerable<TResult?>, CancellationToken, Task<TResult>> run, CancellationToken cancellationToken) where TResult : class
    {
        var batch = new ObjectBatch<TDocument>(Registry);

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

            while (Run(steps.MoveNext))
            {
                yield return steps.Current;
            }
        }

        TStep Run<TStep>(Func<TStep> step)
        {
            try
            {
                return step.Invoke();
            }
            catch (ContractException exception) when (exception.Error is ObjectDeletedError)
            {
                throw new ContractException(new ObjectDeletedError { ObjectIds = Registry.FindDeleted(objectIds) });
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>The client loses every object.</remarks>
    public void Dispose()
    {
        Model.DocumentClosed -= OnModelDocumentClosed;
        Registry.Dispose();
    }

    /// <summary>
    ///     Finds the object at the start of a path and the number of the steps in its name.
    /// </summary>
    /// <remarks>The name of an identifier has several steps, for example <c>SpecTypeId.Boolean.YesNo</c>.</remarks>
    private (object Start, string Name, int NameLength) FindStart(IReadOnlyList<PathStep> steps, TDocument? document)
    {
        var name = string.Empty;

        foreach (var (index, step) in steps.TakeWhile(static step => step is MemberStep).Index())
        {
            name = index == 0 ? step.ToString() : $"{name}.{step}";

            if ((name == SelectionStart ? FindSelection(document) : Model.FindPathStart(name, document)) is { } start)
            {
                return (start, name, index + 1);
            }
        }

        throw new ContractException(new NotFoundError { MissingPart = steps[0].ToString() });
    }

    private List<object>? FindSelection(TDocument? document)
    {
        return document is not null && _selection?.GetSelection(document) is { } references
            ? [..references.References.Select(reference => _selection.FindObject(document, reference)?.Value).OfType<object>()]
            : null;
    }

    private void OnModelDocumentClosed(object? sender, EventArgs eventArgs)
    {
        Registry.ReleaseClosedDocuments();
    }
}

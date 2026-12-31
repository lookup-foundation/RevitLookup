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

using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Backend.Inspection.Objects;

/// <summary>
///     Represents the objects that a client opened.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="documents">The documents of Revit.</param>
/// <param name="revitObjects">The objects of Revit.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="paths">The paths of the objects.</param>
/// <param name="entryPoints">The objects that the Revit API starts from.</param>
/// <param name="composer">The reader of the objects.</param>
/// <remarks>
///     <para>The registry stores an element as its document and its ID, because Revit creates another object for the element after an undo.</para>
///     <para>Any thread can call a method that doesn't state the Revit thread in its remarks.</para>
/// </remarks>
internal sealed class ObjectRegistry<TDocument>(IRevitDocuments<TDocument> documents, IRevitObjects<TDocument> revitObjects, IRevitElements<TDocument> elements, ObjectPaths<TDocument> paths, IRevitEntryPoints entryPoints, ObjectComposer<TDocument> composer) : IDisposable where TDocument : class
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, OpenObject?> _objects = [];

    private bool _isDisposed;
    private int _lastNumber;

    /// <summary>
    ///     Gets the number of open objects.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_lock)
            {
                return _objects.Count;
            }
        }
    }

    /// <summary>
    ///     Opens an object.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <returns>The identifier of the object.</returns>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    public string Add(InspectedSource<TDocument> source)
    {
        var openObject = Create(source);

        lock (_lock)
        {
            var objectId = $"o:{++_lastNumber}";

            if (!_isDisposed)
            {
                _objects.Add(objectId, openObject);
            }

            return objectId;
        }
    }

    /// <summary>
    ///     Finds an open object in Revit.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <returns>The object that Revit contains at this moment. An object without a document has the active one.</returns>
    /// <exception cref="ContractException">The identifier isn't valid, the model doesn't contain the element, or the document is closed.</exception>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    public InspectedSource<TDocument> Resolve(string objectId)
    {
        var openObject = Find(objectId);
        var source = openObject.Source;

        if (source.Document is not null && !documents.IsOpen(source.Document))
        {
            Replace(objectId, openObject: null);
            throw new ContractException(new DocumentClosedError());
        }

        if (openObject.ElementId is { } elementId)
        {
            var element = elements.FindElement(source.Document!, elementId) ?? throw new ContractException(new ObjectDeletedError { ObjectIds = [objectId] });

            return source with { Value = element };
        }

        EnsureExists(source);

        if (source is { Document: null, Value: EventArgs eventArgs } && revitObjects.FindEventDocument(eventArgs) is { } document)
        {
            source = source with { Document = document };
            Replace(objectId, openObject with { Source = source });
        }

        if (source.IsRedirectable)
        {
            source = Redirect(objectId, source);
        }

        return source.Document is null ? source with { Document = documents.ActiveDocument } : source;
    }

    /// <summary>
    ///     Checks that Revit contains the object of a request.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <exception cref="ContractException">The document of the object is closed, or Revit deleted the object.</exception>
    /// <remarks>Between two portions, the person can delete the object and close its document. Only the Revit thread calls the method.</remarks>
    public void EnsureExists(InspectedSource<TDocument> source)
    {
        if (source.Document is not null)
        {
            documents.EnsureOpen(source.Document);
        }

        if (!revitObjects.IsValid(source.Value))
        {
            throw new ContractException(new ObjectDeletedError { ObjectIds = [] });
        }
    }

    /// <summary>
    ///     Finds the open objects that the model doesn't contain.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <returns>The identifiers of the deleted objects. An object of a closed document isn't one of them.</returns>
    /// <remarks>Only the Revit thread calls the method.</remarks>
    public IReadOnlyList<string> FindDeleted(IReadOnlyList<string> objectIds)
    {
        lock (_lock)
        {
            return [..objectIds.Distinct().Where(objectId => _objects.TryGetValue(objectId, out var openObject) && openObject is not null && IsDeleted(openObject))];
        }
    }

    /// <summary>
    ///     Returns the type of an open object.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <returns>The type of the object.</returns>
    /// <exception cref="ContractException">The identifier isn't valid, or the document is closed.</exception>
    public ObjectType GetObjectType(string objectId)
    {
        return Find(objectId).Type;
    }

    /// <summary>
    ///     Releases the stored items of a collection.
    /// </summary>
    /// <param name="objectId">The identifier of the collection.</param>
    /// <remarks>The next request reads the items that Revit contains at that moment.</remarks>
    public void ReleaseItems(string objectId)
    {
        Update(objectId, static openObject => openObject with { Source = openObject.Source with { Items = null } });
    }

    /// <summary>
    ///     Stores the parameters of an object.
    /// </summary>
    /// <param name="objectId">The identifier of the element or of the collection.</param>
    /// <param name="parameters">The declarations of the parameters.</param>
    public void SetParameters(string objectId, IReadOnlyList<InspectedMember> parameters)
    {
        Update(objectId, openObject => openObject with { Parameters = parameters });
    }

    /// <summary>
    ///     Returns the parameters that <see cref="SetParameters" /> stored.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <returns>The declarations of the parameters, or an empty list.</returns>
    /// <exception cref="ContractException">The identifier isn't valid, or the document is closed.</exception>
    public IReadOnlyList<InspectedMember> GetParameters(string objectId)
    {
        return Find(objectId).Parameters;
    }

    /// <summary>
    ///     Releases objects.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    public void Release(IEnumerable<string> objectIds)
    {
        lock (_lock)
        {
            foreach (var objectId in objectIds)
            {
                _objects.Remove(objectId);
            }
        }
    }

    /// <summary>
    ///     Releases the objects of the closed documents.
    /// </summary>
    /// <remarks>
    ///     A request with the identifier of such an object fails with <see cref="DocumentClosedError" />.
    ///     Only the Revit thread calls the method.
    /// </remarks>
    public void ReleaseClosedDocuments()
    {
        lock (_lock)
        {
            var closedObjects = _objects
                .Where(entry => entry.Value?.Source.Document is { } document && !documents.IsOpen(document))
                .Select(static entry => entry.Key)
                .ToList();

            foreach (var objectId in closedObjects)
            {
                _objects[objectId] = null;
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>The registry releases every object and stores no further one.</remarks>
    public void Dispose()
    {
        lock (_lock)
        {
            _isDisposed = true;
            _objects.Clear();
        }
    }

    private bool IsDeleted(OpenObject openObject)
    {
        var source = openObject.Source;

        if (source.Document is not null && !documents.IsOpen(source.Document))
        {
            return false;
        }

        return openObject.ElementId is { } elementId ? elements.FindElement(source.Document!, elementId) is null : !revitObjects.IsValid(source.Value);
    }

    private OpenObject Find(string objectId)
    {
        lock (_lock)
        {
            if (!_objects.TryGetValue(objectId, out var openObject))
            {
                throw new ContractException(new NotFoundError { MissingPart = objectId });
            }

            return openObject ?? throw new ContractException(new DocumentClosedError());
        }
    }

    private OpenObject Create(InspectedSource<TDocument> source)
    {
        var elementId = elements.GetElementId(source.Value);

        var placedSource = source with
        {
            Document = revitObjects.GetDocument(source.Value) ?? (entryPoints.IsApplicationObject(source.Value) ? null : source.Document),
            Path = paths.GetStart(source.Value) ?? source.Path
        };

        return elementId is not null && placedSource.Document is { } document
            ? new OpenObject(source.Type, elementId, placedSource with { Value = document, IsRedirectable = false })
            : new OpenObject(source.Type, ElementId: null, placedSource);
    }

    private InspectedSource<TDocument> Redirect(string objectId, InspectedSource<TDocument> source)
    {
        var target = composer.ReadObject(source.Value, source.Document).RawValue ?? source.Value;
        var openObject = Create(source with { Value = target, IsRedirectable = false });
        Replace(objectId, openObject);

        return openObject.Source with { Value = target };
    }

    private void Update(string objectId, Func<OpenObject, OpenObject> update)
    {
        lock (_lock)
        {
            if (_objects.GetValueOrDefault(objectId) is { } openObject)
            {
                _objects[objectId] = update.Invoke(openObject);
            }
        }
    }

    private void Replace(string objectId, OpenObject? openObject)
    {
        lock (_lock)
        {
            if (_objects.ContainsKey(objectId))
            {
                _objects[objectId] = openObject;
            }
        }
    }

    private sealed record OpenObject(ObjectType Type, long? ElementId, InspectedSource<TDocument> Source)
    {
        /// <summary>
        ///     Gets the declarations of the parameters that the client received.
        /// </summary>
        public IReadOnlyList<InspectedMember> Parameters { get; init; } = [];
    }
}

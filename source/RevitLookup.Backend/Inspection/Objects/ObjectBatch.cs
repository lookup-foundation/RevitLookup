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

using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Backend.Inspection.Objects;

/// <summary>
///     Represents the documents and the objects that one request reads, and the objects that it opens.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="registry">The registry that contains the objects.</param>
/// <param name="documents">The documents of Revit.</param>
/// <remarks>
///     <para>Between two time slices, the person can delete an object and close its document. <see cref="OpenObjects{TDocument}" /> calls <see cref="EnsureExists" /> before each step.</para>
///     <para>Only the Revit thread calls the methods. Any thread can call <see cref="Release" />.</para>
/// </remarks>
public sealed class ObjectBatch<TDocument>(ObjectRegistry<TDocument> registry, IRevitDocuments<TDocument> documents) where TDocument : class
{
    private readonly List<TDocument> _documents = [];
    private readonly Lock _lock = new();
    private readonly List<string> _objectIds = [];
    private bool _isReleased;
    private InspectedSource<TDocument>? _source;

    /// <summary>
    ///     Finds an open object that the request reads.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <returns>The object that Revit contains at this moment.</returns>
    /// <exception cref="ContractException">The identifier isn't valid, the model doesn't contain the element, or the document is closed.</exception>
    public InspectedSource<TDocument> Resolve(string objectId)
    {
        var source = registry.Resolve(objectId);
        Use(source);

        return source;
    }

    /// <summary>
    ///     Finds an open document that the request reads.
    /// </summary>
    /// <param name="documentId">The identifier of the document, or <see langword="null" /> for the active document.</param>
    /// <returns>The document.</returns>
    /// <exception cref="ContractException">The document is closed.</exception>
    public TDocument FindDocument(string? documentId)
    {
        var document = (documentId is null ? documents.ActiveDocument : documents.FindDocument(documentId)) ?? throw new ContractException(new DocumentClosedError());
        Use(document);

        return document;
    }

    /// <summary>
    ///     Adds an object from another place than <see cref="Resolve" />.
    /// </summary>
    /// <param name="source">The object that the request reads until the next object.</param>
    /// <exception cref="ContractException">The document of the object is closed, or Revit deleted the object.</exception>
    public void Use(InspectedSource<TDocument> source)
    {
        if (source.Document is not null)
        {
            Use(source.Document);
        }

        registry.EnsureValid(source);
        _source = source;
    }

    /// <summary>
    ///     Adds a document from another place than <see cref="FindDocument" />.
    /// </summary>
    /// <param name="document">The document that the request reads until the last step.</param>
    /// <exception cref="ContractException">The document is closed.</exception>
    public void Use(TDocument document)
    {
        EnsureOpen(document);

        if (!_documents.Contains(document))
        {
            _documents.Add(document);
        }
    }

    /// <summary>
    ///     Checks that Revit contains the documents and the object that the next step reads.
    /// </summary>
    /// <exception cref="ContractException">A document is closed, or Revit deleted the object.</exception>
    public void EnsureExists()
    {
        foreach (var document in _documents)
        {
            EnsureOpen(document);
        }

        if (_source is not null)
        {
            registry.EnsureValid(_source);
        }
    }

    /// <summary>
    ///     Opens an object.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <returns>The identifier of the object.</returns>
    public string Add(InspectedSource<TDocument> source)
    {
        var objectId = registry.Add(source);

        lock (_lock)
        {
            if (_isReleased)
            {
                registry.Release([objectId]);
            }
            else
            {
                _objectIds.Add(objectId);
            }
        }

        return objectId;
    }

    /// <summary>
    ///     Releases the objects of a request that returns no response.
    /// </summary>
    /// <remarks>The last step of a canceled request can call <see cref="Add" /> after this method.</remarks>
    public void Release()
    {
        lock (_lock)
        {
            _isReleased = true;
            registry.Release(_objectIds);
        }
    }

    private void EnsureOpen(TDocument document)
    {
        if (!documents.IsOpen(document))
        {
            throw new ContractException(new DocumentClosedError());
        }
    }
}

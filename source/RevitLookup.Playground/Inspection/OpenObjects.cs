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
using RevitLookup.Playground.Model;
using RevitLookup.Playground.Model.Elements;

namespace RevitLookup.Playground.Inspection;

/// <summary>
///     Represents the objects with the identifiers that the clients received.
/// </summary>
/// <remarks>An object with the same path in the same document has one identifier. The identifier refers to the last value of the path.</remarks>
internal sealed class OpenObjects
{
    private readonly Dictionary<string, OpenObject> _objects = [];
    private readonly Dictionary<(string? DocumentId, string Path), OpenObject> _objectsByPath = [];
    private readonly Lock _lock = new();
    private int _lastNumber;

    /// <summary>
    ///     An event that is raised when a new connection starts without the identifiers of the previous one.
    /// </summary>
    public event EventHandler? Cleared;

    /// <summary>
    ///     Opens an object that a person finds by its key.
    /// </summary>
    /// <param name="item">The object of the sample.</param>
    /// <returns>The open object.</returns>
    /// <exception cref="ArgumentException"><paramref name="item" /> has no key.</exception>
    public OpenObject Open(SampleObject item)
    {
        return Open(item, item.Key ?? throw new ArgumentException("The object requires a key.", nameof(item)), owner: null);
    }

    /// <summary>
    ///     Opens an object that a member of another object returned.
    /// </summary>
    /// <param name="item">The object of the sample.</param>
    /// <param name="path">The path of the member, which finds the object if it has no key.</param>
    /// <param name="owner">The object with the member, or <see langword="null" /> if the object belongs to the application.</param>
    /// <returns>The open object.</returns>
    public OpenObject Open(SampleObject item, string path, OpenObject? owner)
    {
        var element = item as SampleElement ?? (item.Key is null ? owner?.Element : null);
        var document = element?.Document ?? item as SampleDocument ?? (item.Key is null ? owner?.Document : null);

        lock (_lock)
        {
            var key = (document?.Id, item.Key ?? path);
            var id = _objectsByPath.TryGetValue(key, out var previousObject) ? previousObject.Id : $"o:{++_lastNumber}";
            var openObject = new OpenObject { Id = id, Path = item.Key ?? path, Item = item, Document = document, Element = element };

            _objects[id] = openObject;
            _objectsByPath[key] = openObject;

            return openObject;
        }
    }

    /// <summary>
    ///     Finds an open object.
    /// </summary>
    /// <param name="id">The identifier of the object.</param>
    /// <param name="activeDocument">The document that is open in Revit, or <see langword="null" /> if no document is open.</param>
    /// <returns>The open object.</returns>
    /// <exception cref="ContractException">The identifier isn't valid, the document of the object is closed, or the element is deleted.</exception>
    public OpenObject Get(string id, SampleDocument? activeDocument)
    {
        OpenObject? openObject;
        lock (_lock)
        {
            openObject = _objects.GetValueOrDefault(id);
        }

        return openObject switch
        {
            null => throw new ContractException(new NotFoundError { MissingPart = id }),
            _ when openObject.Exists(activeDocument) => openObject,
            { Element.IsDeleted: true, Document: var document } when document == activeDocument => throw new ContractException(new ObjectDeletedError()),
            _ => throw new ContractException(new DocumentClosedError())
        };
    }

    /// <summary>
    ///     Releases objects.
    /// </summary>
    /// <param name="ids">The identifiers of the objects.</param>
    public void Release(IEnumerable<string> ids)
    {
        lock (_lock)
        {
            foreach (var id in ids)
            {
                if (_objects.Remove(id, out var openObject))
                {
                    _objectsByPath.Remove((openObject.Document?.Id, openObject.Path));
                }
            }
        }
    }

    /// <summary>
    ///     Releases all objects.
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            _objects.Clear();
            _objectsByPath.Clear();
        }

        Cleared?.Invoke(this, EventArgs.Empty);
    }
}

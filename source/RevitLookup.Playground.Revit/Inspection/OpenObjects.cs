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
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Represents the objects with the identifiers that the clients received.
/// </summary>
/// <remarks>Each response contains another identifier for the same object, as in the add-in. An identifier refers to the last value of its path in the document. Only the arguments of an event never change.</remarks>
internal sealed class OpenObjects
{
    private readonly Dictionary<(string? DocumentId, string Path), OpenObject> _objects = [];
    private readonly Dictionary<string, OpenObject> _eventObjects = [];
    private readonly Dictionary<string, (string? DocumentId, string Path)> _keys = [];
    private readonly HashSet<string> _idsWithParameters = [];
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

        return Add(new OpenObject { Id = CreateId(), Path = item.Key ?? path, Item = item, Document = document, Element = element, IsFromEvent = item.Key is null && owner is { IsFromEvent: true } });
    }

    /// <summary>
    ///     Opens the arguments of an event.
    /// </summary>
    /// <param name="arguments">The arguments.</param>
    /// <param name="name">The name of the event.</param>
    /// <param name="document">The document of the event, or <see langword="null" /> if the event belongs to the application.</param>
    /// <returns>The open object.</returns>
    public OpenObject OpenEvent(SampleObject arguments, string name, SampleDocument? document)
    {
        return Add(new OpenObject { Id = CreateId(), Path = name, Item = arguments, Document = document, IsFromEvent = true });
    }

    /// <summary>
    ///     Opens an object that has another identifier.
    /// </summary>
    /// <param name="openObject">The open object.</param>
    /// <returns>The same object with a new identifier.</returns>
    public OpenObject Open(OpenObject openObject)
    {
        return Add(openObject with { Id = CreateId() });
    }

    /// <summary>
    ///     Finds an open object.
    /// </summary>
    /// <param name="id">The identifier of the object.</param>
    /// <returns>The open object.</returns>
    /// <exception cref="ContractException">The identifier isn't valid, the document of the object is closed, or the element is deleted.</exception>
    public OpenObject Get(string id)
    {
        OpenObject? openObject;
        lock (_lock)
        {
            openObject = _keys.TryGetValue(id, out var key) ? _objects[key] with { Id = id } : _eventObjects.GetValueOrDefault(id);
        }

        return openObject switch
        {
            null => throw new ContractException(new NotFoundError { MissingPart = id }),
            { Document.Host.IsClosed: true } => throw new ContractException(new DocumentClosedError()),
            { Element.IsDeleted: true } => throw new ContractException(new ObjectDeletedError()),
            _ => openObject
        };
    }

    /// <summary>
    ///     Stores that a request found the parameters of an object.
    /// </summary>
    /// <param name="id">The identifier of the object.</param>
    public void SetParametersFound(string id)
    {
        lock (_lock)
        {
            _idsWithParameters.Add(id);
        }
    }

    /// <summary>
    ///     Determines whether a request found the parameters of an object.
    /// </summary>
    /// <param name="id">The identifier of the object.</param>
    /// <returns><see langword="true" /> after <see cref="SetParametersFound" />; otherwise, <see langword="false" />.</returns>
    public bool HasFoundParameters(string id)
    {
        lock (_lock)
        {
            return _idsWithParameters.Contains(id);
        }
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
                _keys.Remove(id);
                _eventObjects.Remove(id);
                _idsWithParameters.Remove(id);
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
            _keys.Clear();
            _objects.Clear();
            _eventObjects.Clear();
            _idsWithParameters.Clear();
        }

        Cleared?.Invoke(this, EventArgs.Empty);
    }

    private string CreateId()
    {
        return $"o:{Interlocked.Increment(ref _lastNumber)}";
    }

    private OpenObject Add(OpenObject openObject)
    {
        lock (_lock)
        {
            if (openObject.IsFromEvent)
            {
                _eventObjects.Add(openObject.Id, openObject);
            }
            else
            {
                var key = (openObject.Document?.Id, openObject.Path);
                _keys.Add(openObject.Id, key);
                _objects[key] = openObject;
            }
        }

        return openObject;
    }
}

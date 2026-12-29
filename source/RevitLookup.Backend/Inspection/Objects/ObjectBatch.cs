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

namespace RevitLookup.Backend.Inspection.Objects;

/// <summary>
///     Represents the objects that one request opens.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="registry">The registry that contains the objects.</param>
internal sealed class ObjectBatch<TDocument>(ObjectRegistry<TDocument> registry) where TDocument : class
{
    private readonly Lock _lock = new();
    private readonly List<string> _objectIds = [];
    private bool _isReleased;

    /// <summary>
    ///     Opens an object.
    /// </summary>
    /// <param name="source">The object.</param>
    /// <returns>The identifier of the object.</returns>
    /// <remarks>Only the Revit thread calls the method.</remarks>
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
}

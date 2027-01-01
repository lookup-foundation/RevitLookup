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

using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Objects;

/// <summary>
///     Represents the objects of Revit that the windows opened.
/// </summary>
/// <param name="inspection">The contract that releases the objects.</param>
/// <param name="logger">The logger of the failures.</param>
/// <remarks>
///     <para>Revit stores an object until the last owner releases it. The recipient of an identifier is its first owner.</para>
///     <para>The user interface thread calls the methods.</para>
/// </remarks>
internal sealed partial class OpenObjects(IInspection inspection, ILogger<OpenObjects> logger)
{
    private readonly Dictionary<string, int> _ownerCounts = [];

    /// <summary>
    ///     Gets the number of the open objects.
    /// </summary>
    public int Count => _ownerCounts.Count;

    /// <summary>
    ///     Adds the objects of a response or an event of Revit with their first owner.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    public void Add(IReadOnlyCollection<string> objectIds)
    {
        _ownerCounts.EnsureCapacity(_ownerCounts.Count + objectIds.Count);

        foreach (var objectId in objectIds)
        {
            CollectionsMarshal.GetValueRefOrAddDefault(_ownerCounts, objectId, out _)++;
        }
    }

    /// <summary>
    ///     Adds the objects of a response with their first owner. After a cancellation, releases them and ends the operation.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken" /> of the request.</param>
    /// <exception cref="OperationCanceledException">The request is canceled.</exception>
    /// <remarks>A response can arrive after the cancellation, and its objects have no owner then.</remarks>
    public void Receive(IReadOnlyCollection<string> objectIds, CancellationToken cancellationToken)
    {
        Add(objectIds);

        if (cancellationToken.IsCancellationRequested)
        {
            Release(objectIds);
            cancellationToken.ThrowIfCancellationRequested();
        }
    }

    /// <summary>
    ///     Adds an owner to open objects.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <returns>The identifiers that the owner releases. The list excludes the ones that <see cref="Add" /> didn't receive.</returns>
    public IReadOnlyList<string> Retain(IEnumerable<string> objectIds)
    {
        var retainedIds = objectIds.Where(_ownerCounts.ContainsKey).ToArray();

        foreach (var objectId in retainedIds)
        {
            _ownerCounts[objectId]++;
        }

        return retainedIds;
    }

    /// <summary>
    ///     Removes an owner of each object and releases the objects without owners in Revit.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <remarks>If <see cref="Add" /> didn't receive an identifier, its object remains open in Revit.</remarks>
    public void Release(IEnumerable<string> objectIds)
    {
        var releasedIds = new List<string>();
        foreach (var objectId in objectIds)
        {
            if (!_ownerCounts.TryGetValue(objectId, out var ownerCount))
            {
                continue;
            }

            if (ownerCount > 1)
            {
                _ownerCounts[objectId] = ownerCount - 1;
            }
            else
            {
                _ownerCounts.Remove(objectId);
                releasedIds.Add(objectId);
            }
        }

        if (releasedIds.Count > 0)
        {
            _ = ReleaseAsync(releasedIds);
        }
    }

    private async Task ReleaseAsync(IReadOnlyList<string> objectIds)
    {
        try
        {
            await inspection.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = objectIds }, CancellationToken.None);
        }
        catch (Exception exception) when (exception is RemoteRpcException || exception.IsConnectionClosed)
        {
            LogReleaseFailed(logger, exception, objectIds.Count);
        }
    }

    [LoggerMessage(LogLevel.Debug, "{ObjectCount} objects remain open in Revit")]
    private static partial void LogReleaseFailed(ILogger logger, Exception exception, int objectCount);
}

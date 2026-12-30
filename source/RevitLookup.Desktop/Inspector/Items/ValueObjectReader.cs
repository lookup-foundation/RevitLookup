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

using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Reads the objects that a member returns for the objects of a set.
/// </summary>
/// <param name="target">The set and the member.</param>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="timeProvider">The clock that measures the responses.</param>
internal sealed class ValueObjectReader(ValuesTarget target, ObjectReader objectReader, OpenObjects openObjects, TimeProvider timeProvider) : ItemRowReader
{
    private readonly List<(string ObjectId, string? Identity)> _objects = [];
    private Action<int, int>? _showCount;

    /// <summary>
    ///     Gets a value indicating whether the member returned variants to the last <see cref="ReadAsync(Action{int, int}, CancellationToken)" />.
    /// </summary>
    public bool HasVariants { get; private set; }

    /// <summary>
    ///     Reads the objects.
    /// </summary>
    /// <param name="showCount">The function that shows the number of the read objects of the set and the number of all of them.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the identifiers of the objects in the order of the set. If several members return the same object, the list contains it once.
    /// </returns>
    /// <remarks>The caller releases the objects.</remarks>
    public async Task<IReadOnlyList<string>> ReadAsync(Action<int, int> showCount, CancellationToken cancellationToken)
    {
        _objects.Clear();
        HasVariants = false;
        _showCount = showCount;

        try
        {
            await ReadReadableAsync(CreateRows(target.OwnerIds), cancellationToken);
            string[] uniqueIds = [..target.HasItems ? await SelectUniqueItemsAsync(cancellationToken) : _objects.DistinctBy(static item => item.Identity ?? item.ObjectId).Select(static item => item.ObjectId)];
            openObjects.Release(_objects.Select(static item => item.ObjectId).Except(uniqueIds));

            return uniqueIds;
        }
        catch
        {
            openObjects.Release(_objects.Select(static item => item.ObjectId));
            throw;
        }
    }

    /// <inheritdoc />
    protected override Task ReadAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        return ReadReadableAsync(rows, cancellationToken);
    }

    /// <inheritdoc />
    protected override ItemRow[] SelectNextRows(IEnumerable<ItemRow> rows)
    {
        return [..rows];
    }

    /// <inheritdoc />
    /// <remarks>If one object can't be read, the base class repeats the request for the parts of the rows.</remarks>
    protected override async Task ReadContentAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        var receivedObjects = new List<(string ObjectId, string? Identity)>();

        try
        {
            for (var position = 0; position < rows.Count;)
            {
                var values = await objectReader.ReadValuesAsync([..rows.Skip(position).Select(row => row.ObjectId)], target.MemberPath, cancellationToken);
                await AddObjectsAsync(values, receivedObjects, cancellationToken);
                position += values.Count;

                if (position < rows.Count)
                {
                    _showCount?.Invoke(rows[position].Index, target.OwnerIds.Count);
                }
            }
        }
        catch
        {
            openObjects.Release(receivedObjects.Select(static item => item.ObjectId));
            throw;
        }

        _objects.AddRange(receivedObjects);
    }

    private async Task AddObjectsAsync(IReadOnlyList<InspectedValue?> values, List<(string ObjectId, string? Identity)> receivedObjects, CancellationToken cancellationToken)
    {
        receivedObjects.AddRange(values.Where(static value => value is ObjectValue or ImageValue).Select(static value => (value!.ObjectId!, (value as ObjectValue)?.Identity)));

        // One portion of the Revit thread responds to several requests
        string[] collectionIds = [..values.OfType<CollectionValue>().Select(static value => value.ObjectId)];
        var requests = collectionIds.Select(collectionId => objectReader.GetItemsAsync(collectionId, cancellationToken)).ToArray();
        // The collections of one member have one kind
        var members = collectionIds is [var firstId, ..] ? objectReader.GetMembersAsync(firstId, cancellationToken) : Task.FromResult<IReadOnlyList<InspectedMember>>([]);
        await Task.WhenAll([..requests, members]).ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
        openObjects.Release(collectionIds);
        receivedObjects.AddRange(requests.Where(static request => request.IsCompletedSuccessfully).SelectMany(static request => request.Result).Select(static itemId => (itemId, default(string))));

        await Task.WhenAll(requests);
        HasVariants |= (await members).HasVariants;
    }

    private async Task<IEnumerable<string>> SelectUniqueItemsAsync(CancellationToken cancellationToken)
    {
        var rows = CreateRows(_objects.Select(static item => item.ObjectId));
        await new ItemReader(objectReader, timeProvider).ReadUnreadAsync(rows, cancellationToken);

        return rows.DistinctBy(static row => row.Item?.Identity ?? row.ObjectId).Select(static row => row.ObjectId);
    }

    private static ItemRow[] CreateRows(IEnumerable<string> objectIds)
    {
        return [..objectIds.Select(static (objectId, index) => new ItemRow(index, objectId, content: null, static (_, _) => { }))];
    }
}

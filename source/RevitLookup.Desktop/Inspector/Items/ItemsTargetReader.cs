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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects;

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Reads the objects of a collection, or the objects that a member returns for a set.
/// </summary>
/// <param name="target">The collection, or the set with the member.</param>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="timeProvider">The clock that measures the responses.</param>
internal sealed class ItemsTargetReader(ItemsTarget target, ObjectReader objectReader, OpenObjects openObjects, TimeProvider timeProvider)
{
    private readonly ValueObjectReader? _valueReader = target is ValuesTarget values ? new ValueObjectReader(values, objectReader, openObjects, timeProvider) : null;

    /// <summary>
    ///     Reads the identifiers of the objects.
    /// </summary>
    /// <param name="showCount">The function that shows the number of the read objects of the set and the number of all of them. The reading of a collection doesn't call it.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the objects in the order of the collection or the set.
    /// </returns>
    /// <remarks>The caller releases the objects.</remarks>
    public Task<GetItemsResult> ReadAsync(Action<int, int> showCount, CancellationToken cancellationToken)
    {
        return _valueReader is null ? objectReader.GetItemsAsync(target.ObjectIds[0], cancellationToken) : _valueReader.ReadAsync(showCount, cancellationToken);
    }

    /// <summary>
    ///     Reads the parameters of an element if the collection contains them.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the parameters, or <see langword="null" /> if the objects aren't the parameters of an element.
    /// </returns>
    public async Task<ParametersTarget?> FindParametersAsync(CancellationToken cancellationToken)
    {
        return target is CollectionTarget { Element: not null } collection ? collection.CreateParameters(await objectReader.GetParametersAsync(collection.ObjectId, cancellationToken)) : null;
    }
}

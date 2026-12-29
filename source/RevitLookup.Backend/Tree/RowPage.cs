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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Backend.Tree;

/// <summary>
///     Represents the requested part of the rows of one level, which can consist of several lists.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="skip">The number of rows before the part.</param>
/// <param name="take">The maximum number of rows in the part.</param>
/// <param name="batch">The objects of the rows.</param>
internal sealed class RowPage<TDocument>(int skip, int take, ObjectBatch<TDocument> batch) where TDocument : class
{
    private readonly List<TreeRow> _rows = [];
    private int _totalCount;

    /// <summary>
    ///     Gets the objects of the rows.
    /// </summary>
    public ObjectBatch<TDocument> Batch => batch;

    /// <summary>
    ///     Adds a list to the level.
    /// </summary>
    /// <typeparam name="T">The type of the items.</typeparam>
    /// <param name="items">The items of the list.</param>
    /// <returns>The items that belong to the requested part.</returns>
    public IEnumerable<T> Select<T>(IReadOnlyList<T> items)
    {
        var start = Math.Max(skip - _totalCount, 0);
        var end = Math.Min((long)skip + take - _totalCount, items.Count);
        _totalCount += items.Count;

        return GetItems();

        IEnumerable<T> GetItems()
        {
            for (var i = start; i < end; i++)
            {
                yield return items[i];
            }
        }
    }

    /// <summary>
    ///     Adds the row of a selected item.
    /// </summary>
    /// <param name="row">The row.</param>
    public void Add(TreeRow row)
    {
        _rows.Add(row);
    }

    /// <summary>
    ///     Creates the response.
    /// </summary>
    /// <returns>The rows of the part and the number of rows in the level.</returns>
    public TreeRows ToRows()
    {
        return new TreeRows
        {
            Rows = _rows,
            Skip = skip,
            TotalCount = _totalCount
        };
    }
}

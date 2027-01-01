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
using System.Collections.Specialized;
using RevitLookup.Desktop.Inspector.Items;

namespace RevitLookup.Desktop.Inspector.Comparison.Table;

/// <summary>
///     Contains the objects of an <see cref="ObjectTableView" />.
/// </summary>
/// <remarks>A <see cref="Avalonia.Controls.DataGrid" /> creates all visible cells again after an assignment of another list. After a reset of the same list, it uses the previous cells.</remarks>
internal sealed class ObjectRows : IReadOnlyList<ItemRow>, INotifyCollectionChanged
{
    private IReadOnlyList<ItemRow> _rows = [];

    /// <inheritdoc />
    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    /// <inheritdoc />
    public int Count => _rows.Count;

    /// <inheritdoc />
    public ItemRow this[int index] => _rows[index];

    /// <summary>
    ///     Replaces the objects.
    /// </summary>
    /// <param name="rows">The objects in the order of the table.</param>
    public void Show(IReadOnlyList<ItemRow> rows)
    {
        if (ReferenceEquals(rows, _rows))
        {
            return;
        }

        _rows = rows;
        Reset();
    }

    /// <summary>
    ///     Creates the rows of the table again for the same objects.
    /// </summary>
    public void Reset()
    {
        CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    /// <inheritdoc />
    public IEnumerator<ItemRow> GetEnumerator()
    {
        return _rows.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}

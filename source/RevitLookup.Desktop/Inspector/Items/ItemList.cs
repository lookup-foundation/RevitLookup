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
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Represents the objects of one collection in the list of a step.
/// </summary>
internal sealed class ItemList : IDisposable
{
    private readonly ItemReader _itemReader;
    private readonly ObjectReader _objectReader;
    private readonly Action<ItemRow, bool> _open;
    private readonly OpenObjects _openObjects;
    private readonly TimeProvider _timeProvider;
    private int _firstVisibleIndex;
    private IReadOnlyList<string> _receivedIds = [];
    private IReadOnlyList<ItemRow> _replacedRows = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ItemList" /> class.
    /// </summary>
    /// <param name="objectReader">The requests to Revit.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="timeProvider">The clock that measures the responses.</param>
    /// <param name="open">A function that opens an object. The second argument is <see langword="true" /> for a new window.</param>
    public ItemList(ObjectReader objectReader, OpenObjects openObjects, TimeProvider timeProvider, Action<ItemRow, bool> open)
    {
        _objectReader = objectReader;
        _openObjects = openObjects;
        _open = open;
        _timeProvider = timeProvider;
        _itemReader = new ItemReader(objectReader, timeProvider);
    }

    /// <summary>
    ///     An event that is raised when Revit returns the texts of objects.
    /// </summary>
    public event EventHandler? RowsRead
    {
        add => _itemReader.RowsRead += value;
        remove => _itemReader.RowsRead -= value;
    }

    /// <summary>
    ///     An event that is raised when Revit rejects a request.
    /// </summary>
    public event EventHandler<RequestFailedEventArgs>? Failed
    {
        add => _itemReader.Failed += value;
        remove => _itemReader.Failed -= value;
    }

    /// <summary>
    ///     Gets the objects in the order of the collection.
    /// </summary>
    public IReadOnlyList<ItemRow> Rows { get; private set; } = [];

    /// <summary>
    ///     Gets the kind of <see cref="Rows" />.
    /// </summary>
    public ItemKind Kind { get; private set; } = ItemKind.Item;

    /// <summary>
    ///     Gets a value indicating whether a search waits for the texts of objects.
    /// </summary>
    public bool HasUnreadRows => _itemReader.HasUnreadRows;

    /// <summary>
    ///     Gets a value indicating whether a visible object has no texts.
    /// </summary>
    public bool HasUnreadVisibleRows => _itemReader.HasUnreadVisibleRows;

    /// <summary>
    ///     Gets a value indicating whether a row shows the previous quantity until the next reading.
    /// </summary>
    public bool HasOutdatedQuantities => Rows.Any(static row => row.HasOutdatedQuantity);

    /// <summary>
    ///     Replaces the objects.
    /// </summary>
    /// <param name="items">The next objects. The list releases them.</param>
    /// <param name="rowCount">The number of the rows that fit into the list, or <see langword="null" /> if a search requires the texts of all objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous read operation.</returns>
    /// <remarks>If the number of the objects changed, <see cref="Rows" /> contains the previous objects until Revit returns the texts of the next ones, but at most during <see cref="InspectorViewModel.ReplacementDelay" />.</remarks>
    public async Task LoadAsync(GetItemsResult items, int? rowCount, CancellationToken cancellationToken)
    {
        var kind = items.AreVariants ? ItemKind.Variant : ItemKind.Item;
        var rows = CreateRows(items.ObjectIds, kind);

        try
        {
            if (Rows.Count > 0 && Rows.Count != rows.Length)
            {
                await PrepareAsync(rowCount is { } count ? [..rows.Skip(Math.Min(_firstVisibleIndex, rows.Length - count)).Take(count)] : rows, cancellationToken);
            }
        }
        catch
        {
            _openObjects.Release(items.ObjectIds);
            throw;
        }

        Kind = kind;
        Show(rows);
        _openObjects.Release(_receivedIds);
        _receivedIds = items.ObjectIds;
    }

    /// <summary>
    ///     Finds the current row of an object after the last change of <see cref="Rows" />.
    /// </summary>
    /// <param name="previousRow">The row before the change.</param>
    /// <returns>The row at the same position. If the number of the objects changed, the row of the same object, or <see langword="null" /> if Revit hasn't returned this object.</returns>
    public ItemRow? FindCurrent(InspectorRow? previousRow)
    {
        if (previousRow is not ItemRow row || Rows.Contains(row))
        {
            return previousRow as ItemRow;
        }

        if (_replacedRows.Contains(row))
        {
            return Rows[row.Index];
        }

        return Rows.FirstOrDefault(currentRow => currentRow.Item is { } item && item.Identity.Equals(row.Item?.Identity));
    }

    /// <summary>
    ///     Finds the objects with a text in their names or values.
    /// </summary>
    /// <param name="searchText">The text. If the text is empty, the method returns every object.</param>
    /// <returns>The objects in the order of the collection.</returns>
    public IReadOnlyList<ItemRow> Find(string searchText)
    {
        return searchText.Length == 0 ? Rows : Rows.Where(row => row.IsFound(searchText)).ToArray();
    }

    /// <summary>
    ///     Selects the objects of rows that Revit returned.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="session">The session with the open documents.</param>
    /// <param name="documentId">The identifier of the document with the collection, or <see langword="null" />.</param>
    /// <param name="hasPath"><see langword="true" /> if Revit finds the collection by its path; otherwise, <see langword="false" />.</param>
    /// <param name="code">The C# expression of the collection, or <see langword="null" />.</param>
    /// <param name="collection">The collection, or <see langword="null" /> if only its declared type is known.</param>
    /// <returns>The objects without the deleted ones.</returns>
    public static IReadOnlyList<CopiedObject> CreateCopiedObjects(IReadOnlyList<ItemRow> rows, RevitSession session, string? documentId, bool hasPath, CodeExpression? code, InspectedObject? collection)
    {
        return rows.Where(row => row.Item is not null).Select(row => CopiedObject.Create(row.Item!, session, documentId, hasPath, code?.CreateItem(row.Index, collection))).ToArray();
    }

    /// <summary>
    ///     Reads the objects of rows that Revit didn't return.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    public Task ReadAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        return _itemReader.ReadMissingAsync(rows, cancellationToken);
    }

    /// <summary>
    ///     Reads the descriptions of objects.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="includesUnread"><see langword="true" /> to read each object; <see langword="false" /> to use the objects that Revit already returned.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the objects without the deleted ones. The description of a single object contains its commands.
    /// </returns>
    public async Task<IReadOnlyList<InspectedObject>> DescribeAsync(IReadOnlyList<ItemRow> rows, bool includesUnread, CancellationToken cancellationToken)
    {
        if (rows is [{ CanOpen: true } row])
        {
            return await _objectReader.DescribeAsync([row.ObjectId], cancellationToken);
        }

        if (includesUnread)
        {
            await ReadAsync(rows, cancellationToken);
        }

        return rows.Select(item => item.Item).OfType<InspectedObject>().ToArray();
    }

    /// <summary>
    ///     Reads the texts of the visible objects.
    /// </summary>
    /// <param name="rows">The visible rows of the list.</param>
    public void SetVisibleRows(IEnumerable<InspectorRow> rows)
    {
        var visibleRows = rows.OfType<ItemRow>().ToArray();

        _firstVisibleIndex = visibleRows is [var firstRow, ..] ? firstRow.Index : 0;
        _itemReader.SetVisibleRows(visibleRows);
    }

    /// <summary>
    ///     Reads the texts of all objects.
    /// </summary>
    public void ReadAll()
    {
        _itemReader.SetQueue([.. Rows]);
    }

    /// <summary>
    ///     Reads only the texts of the visible objects.
    /// </summary>
    public void ReadVisible()
    {
        _itemReader.SetQueue([]);
    }

    /// <summary>
    ///     Cancels the requests of the texts.
    /// </summary>
    public void Stop()
    {
        _itemReader.Stop();
    }

    /// <summary>
    ///     Marks the texts as unread.
    /// </summary>
    public void MarkUnread()
    {
        foreach (var row in Rows)
        {
            row.MarkUnread();
        }
    }

    /// <summary>
    ///     Marks the quantities as unread after a change of the units.
    /// </summary>
    public void MarkQuantitiesUnread()
    {
        _itemReader.Stop();

        foreach (var row in Rows)
        {
            row.MarkQuantityUnread();
        }
    }

    /// <summary>
    ///     Shows the quantities with the digits that the settings select.
    /// </summary>
    public void UpdateNumbers()
    {
        foreach (var row in Rows)
        {
            row.UpdateNumbers(_objectReader.DecimalDigitCount);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _openObjects.Release(_receivedIds);
    }

    private ItemRow[] CreateRows(IReadOnlyList<string> itemIds, ItemKind kind)
    {
        var previousRows = Rows.Count == itemIds.Count ? Rows : [];

        return itemIds.Select((itemId, index) => new ItemRow(index, itemId, index < previousRows.Count ? previousRows[index].Content : null, _open) { Kind = kind }).ToArray();
    }

    private void Show(ItemRow[] rows)
    {
        _replacedRows = Rows.Count == rows.Length ? Rows : [];
        Rows = rows;
    }

    /// <summary>
    ///     Reads the texts of rows before the list shows them.
    /// </summary>
    private async Task PrepareAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        using var delay = new CancellationTokenSource(InspectorViewModel.ReplacementDelay, _timeProvider);
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, delay.Token);

        try
        {
            await _itemReader.ReadMissingAsync(rows, waiting.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
        }
    }
}

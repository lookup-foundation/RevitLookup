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

using System.Globalization;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Represents the items of a collection or several selected objects.
/// </summary>
/// <remarks>The list contains a row for each item, and Revit describes only the visible items. The search reads all of them.</remarks>
internal sealed class ItemsStep : InspectorStep
{
    private readonly ItemReader _itemReader;
    private readonly ObjectReader _objectReader;
    private readonly OpenObjects _openObjects;
    private readonly ItemsTarget _target;
    private ItemRow[] _items = [];
    private IReadOnlyList<string> _receivedIds = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ItemsStep" /> class.
    /// </summary>
    /// <param name="target">The collection or the selected objects.</param>
    /// <param name="objectReader">The requests to Revit.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="timeProvider">The clock that measures the responses.</param>
    public ItemsStep(ItemsTarget target, ObjectReader objectReader, OpenObjects openObjects, TimeProvider timeProvider) : base(target, openObjects)
    {
        _target = target;
        _objectReader = objectReader;
        _openObjects = openObjects;
        _itemReader = new ItemReader(objectReader, timeProvider);
        _itemReader.RowsRead += OnItemReaderRowsRead;
        _itemReader.Failed += OnItemReaderFailed;
    }

    /// <inheritdoc />
    public override string SearchPrompt => "Search objects";

    /// <inheritdoc />
    public override string EmptyText => "No objects found";

    /// <inheritdoc />
    /// <remarks>Only the search reads items that a person can cancel.</remarks>
    public override bool CanCancel => _itemReader.HasUnreadRows;

    /// <summary>
    ///     Gets the number of the items.
    /// </summary>
    public string CountText => _items.Length == 1 ? "1 item" : string.Create(CultureInfo.InvariantCulture, $"{_items.Length:N0} items");

    /// <inheritdoc />
    public override void Arrange()
    {
        Show(SearchText.Length == 0 ? _items : _items.Where(IsFound).ToArray());
        UpdateStatus();

        _itemReader.SetQueue(SearchText.Length == 0 ? [] : _items);
    }

    /// <inheritdoc />
    /// <remarks>The reading of the visible items continues, because the rows show nothing without it.</remarks>
    public override void Cancel()
    {
        _itemReader.SetQueue([]);
    }

    /// <summary>
    ///     Opens an item.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the item in a new window; otherwise, <see langword="false" />.</param>
    public void Open(ItemRow item, bool isNewWindow)
    {
        SelectedRow = item;
        OpenTarget(new ObjectTarget { ObjectId = item.ObjectId, Name = item.Name }, isNewWindow);
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        base.Dispose();
        _openObjects.Release(_receivedIds);
    }

    /// <inheritdoc />
    protected override async Task LoadAsync(CancellationToken cancellationToken)
    {
        switch (_target)
        {
            case CollectionTarget collection:
                var itemIds = await _objectReader.GetItemsAsync(collection.ObjectId, cancellationToken);
                ShowItems(itemIds);
                _openObjects.Release(_receivedIds);
                _receivedIds = itemIds;
                break;
            case SelectionTarget selection:
                ShowItems(selection.SelectedIds);
                break;
        }

        CompleteLoading();
        Arrange();
    }

    /// <inheritdoc />
    protected override void ReadVisibleRows()
    {
        _itemReader.SetVisibleRows(VisibleRows.OfType<ItemRow>().ToArray());
    }

    /// <inheritdoc />
    protected override void StopReading()
    {
        _itemReader.Stop();
    }

    /// <inheritdoc />
    protected override void MarkUnread()
    {
        foreach (var item in _items)
        {
            item.MarkUnread();
        }
    }

    /// <inheritdoc />
    protected override void MarkRowsOutdated()
    {
        foreach (var item in _items)
        {
            item.IsOutdated = item.Content is not null;
        }
    }

    // Revit returns other identifiers for the same items after each request
    private void ShowItems(IReadOnlyList<string> itemIds)
    {
        var previousItems = _items.Length == itemIds.Count ? _items : [];
        var selectedIndex = Array.IndexOf(previousItems, SelectedRow);

        _items = itemIds.Select((itemId, index) => new ItemRow(this, itemId, index < previousItems.Length ? previousItems[index].Content : null)).ToArray();
        SelectedRow = selectedIndex < 0 ? null : _items[selectedIndex];
        OnPropertyChanged(nameof(CountText));
    }

    private bool IsFound(ItemRow item)
    {
        return item.Content is { } content && (content.Name.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase) || content.Description?.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase) is true);
    }

    private void UpdateStatus()
    {
        var readCount = SearchText.Length == 0 ? _items.Length : _items.Count(item => !item.IsUnread);
        Status = readCount == _items.Length ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"{readCount:N0} of {_items.Length:N0} items read");
    }

    private void OnItemReaderRowsRead(object? sender, EventArgs eventArgs)
    {
        if (LongestNames.Count == 0)
        {
            MeasureNames(_items.Where(item => item.Content is not null).Select(item => item.Name));
        }

        if (SearchText.Length > 0)
        {
            Arrange();
        }
    }

    private void OnItemReaderFailed(object? sender, Exception exception)
    {
        Fail(exception);
    }
}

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
    private readonly ItemList _items;
    private readonly ItemsTarget _target;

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
        _items = new ItemList(objectReader, openObjects, timeProvider, Open);
        _items.RowsRead += OnItemsRowsRead;
        _items.Failed += OnItemsFailed;
    }

    /// <inheritdoc />
    public override string SearchPrompt => "Search objects";

    /// <inheritdoc />
    public override string EmptyText => "No objects found";

    /// <inheritdoc />
    /// <remarks>Only the search reads items that a person can cancel.</remarks>
    public override bool CanCancel => _items.HasUnreadRows;

    /// <summary>
    ///     Gets the number of the items.
    /// </summary>
    public string CountText => _items.Rows.Count == 1 ? "1 item" : string.Create(CultureInfo.InvariantCulture, $"{_items.Rows.Count:N0} items");

    /// <inheritdoc />
    public override void Arrange()
    {
        Show(_items.Find(SearchText));
        UpdateStatus();

        if (SearchText.Length == 0)
        {
            _items.ReadVisible();
        }
        else
        {
            _items.ReadAll();
        }
    }

    /// <inheritdoc />
    /// <remarks>The reading of the visible items continues, because the rows show nothing without it.</remarks>
    public override void Cancel()
    {
        _items.ReadVisible();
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
        _items.Dispose();
    }

    /// <inheritdoc />
    protected override async Task LoadAsync(CancellationToken cancellationToken)
    {
        switch (_target)
        {
            case CollectionTarget collection:
                await _items.LoadAsync(collection.ObjectId, cancellationToken);
                break;
            case SelectionTarget selection:
                _items.Show(selection.SelectedIds);
                break;
        }

        OnPropertyChanged(nameof(CountText));
        CompleteLoading();
        Arrange();
        SelectedRow = _items.FindCurrent(SelectedRow);
    }

    /// <inheritdoc />
    protected override void ReadVisibleRows()
    {
        _items.SetVisibleRows(VisibleRows);
    }

    /// <inheritdoc />
    protected override void StopReading()
    {
        _items.Stop();
    }

    /// <inheritdoc />
    protected override void MarkUnread()
    {
        _items.MarkUnread();
    }

    /// <inheritdoc />
    protected override void MarkRowsOutdated()
    {
        _items.MarkOutdated();
    }

    private void UpdateStatus()
    {
        var itemCount = _items.Rows.Count;
        var readCount = SearchText.Length == 0 ? itemCount : _items.Rows.Count(item => !item.IsUnread);
        Status = readCount == itemCount ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"{readCount:N0} of {itemCount:N0} items read");
    }

    private void OnItemsRowsRead(object? sender, EventArgs eventArgs)
    {
        if (LongestNames.Count == 0)
        {
            MeasureNames(_items.Rows.Where(item => item.Content is not null).Select(item => item.Name));
        }

        if (SearchText.Length > 0)
        {
            Arrange();
        }
    }

    private void OnItemsFailed(object? sender, Exception exception)
    {
        Fail(exception);
    }
}

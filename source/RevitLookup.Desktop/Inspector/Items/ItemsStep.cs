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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Represents the items of one collection, or of the collections that a member returns for a set.
/// </summary>
/// <remarks>The list contains a row for each item, and Revit describes only the visible items. The search reads all of them.</remarks>
internal sealed class ItemsStep : InspectorStep
{
    private readonly ItemList _items;
    private readonly ObjectReader _objectReader;
    private readonly RevitSession _session;
    private readonly ItemsTarget _target;
    private readonly ValueObjectReader? _valueReader;
    private InspectedObject? _requestedVariant;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ItemsStep" /> class.
    /// </summary>
    /// <param name="target">The objects.</param>
    /// <param name="objectReader">The requests to Revit.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="session">The session with the open documents.</param>
    /// <param name="timeProvider">The clock that measures the responses.</param>
    public ItemsStep(ItemsTarget target, ObjectReader objectReader, OpenObjects openObjects, RevitSession session, TimeProvider timeProvider) : base(target, openObjects, timeProvider)
    {
        _target = target;
        _objectReader = objectReader;
        _session = session;
        _valueReader = target is ValuesTarget values ? new ValueObjectReader(values, objectReader, openObjects, timeProvider) : null;
        _items = new ItemList(objectReader, openObjects, timeProvider, Open);
        _items.RowsRead += OnItemsRowsRead;
        _items.Failed += OnItemsFailed;
    }

    /// <summary>
    ///     An event that is raised when Revit returns the parameters of an element for the collection.
    /// </summary>
    public event EventHandler<ParametersFoundEventArgs>? ParametersFound;

    /// <inheritdoc />
    public override string SearchPrompt => "Search objects";

    /// <inheritdoc />
    public override string EmptyText => CanShowAll ? "No objects found" : "No items";

    /// <inheritdoc />
    /// <remarks>A person can cancel the reading of the collection and the search, which reads all items.</remarks>
    public override bool CanCancel => IsLoading || _items.HasUnreadRows;

    /// <inheritdoc />
    public override string CountText => HasList ? (_items.Kind is ItemKind.Variant ? RowNoun.Variant : RowNoun.Item).Format(_items.Rows.Count) : string.Empty;

    /// <inheritdoc />
    public override bool HasOutdatedQuantities => _items.HasOutdatedQuantities;

    /// <inheritdoc />
    protected override bool HasUnreadVisibleRows => _items.HasUnreadVisibleRows;

    /// <summary>
    ///     Selects a variant when Revit returns the items.
    /// </summary>
    /// <param name="variant">The variant that Revit returned.</param>
    /// <remarks>The step reads all items until it finds the variant.</remarks>
    public void Find(InspectedObject variant)
    {
        _requestedVariant = variant;
        Arrange();
        FindRequestedVariant();
    }

    /// <inheritdoc />
    public override void Start()
    {
        base.Start();
        FindRequestedVariant();
    }

    /// <inheritdoc />
    public override void Arrange()
    {
        Show(_items.Find(SearchText));
        UpdateStatus();

        if (SearchText.Length == 0 && _requestedVariant is null)
        {
            _items.ReadVisible();
        }
        else
        {
            _items.ReadAll();
        }
    }

    /// <inheritdoc />
    /// <remarks>After a search, the reading of the visible items continues, because the rows show nothing without it.</remarks>
    public override void Cancel()
    {
        if (IsLoading)
        {
            CancelReading();
            UpdateStatus();
        }

        _requestedVariant = null;
        _items.ReadVisible();
    }

    /// <inheritdoc />
    public override void ReadQuantities()
    {
        _items.MarkQuantitiesUnread();

        if (State is StepState.Open or StepState.Preparing)
        {
            Arrange();
            ReadVisibleRows();
        }
    }

    /// <inheritdoc />
    public override void UpdateNumbers()
    {
        _items.UpdateNumbers();
    }

    /// <inheritdoc />
    public override CopyChoices GetCopyChoices(IReadOnlyList<InspectedObject> objects)
    {
        return ObjectClipboardFormatter.GetChoices(CreateCopiedItems());
    }

    /// <inheritdoc />
    public override async Task<string> CreateCopyTextAsync(CopyFormat format, CancellationToken cancellationToken)
    {
        await _items.ReadAsync(GetSelectedRows<ItemRow>(), cancellationToken);

        return await new ObjectClipboardFormatter(_objectReader).CreateAsync(format, CreateCopiedItems(), cancellationToken);
    }

    /// <inheritdoc />
    public override Task<IReadOnlyList<InspectedObject>> DescribeSelectionAsync(bool includesUnread, CancellationToken cancellationToken)
    {
        return _items.DescribeAsync(GetSelectedRows<ItemRow>(), includesUnread, cancellationToken);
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
        var items = _valueReader is null ? await _objectReader.GetItemsAsync(_target.ObjectIds[0], cancellationToken) : await _valueReader.ReadAsync(ShowReadCount, cancellationToken);
        await _items.LoadAsync(items, SearchText.Length == 0 ? FittingRowCount : null, cancellationToken);

        if (!IsLoaded && _target is CollectionTarget { Element: not null } collection && collection.CreateParameters(await _objectReader.GetParametersAsync(collection.ObjectId, cancellationToken)) is { } target)
        {
            ParametersFound?.Invoke(this, new ParametersFoundEventArgs(target));
            return;
        }

        Target = Target is ValuesTarget values ? values.CreateCounted(items.ObjectIds.Count) : Target;
        CompleteLoading();
        OnPropertyChanged(nameof(CountText));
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

    private void FindRequestedVariant()
    {
        if (IsVisible && _requestedVariant is { } variant && ItemRow.FindVariant(_items.Rows, variant) is { } row)
        {
            _requestedVariant = null;
            Arrange();
            ShowRow(row);
        }
    }

    private void Open(ItemRow item, bool isNewWindow)
    {
        SelectedRow = item;
        OpenTarget(new ObjectTarget { ObjectId = item.ObjectId, Name = item.ObjectName, Code = Target.Code?.CreateItem(item.Index, collection: null), Path = item.GetPath(Target.Path) }, isNewWindow);
    }

    private IReadOnlyList<CopiedObject> CreateCopiedItems()
    {
        return ItemList.CreateCopiedObjects(GetSelectedRows<ItemRow>(), _session, DocumentId, Target.Path is not null, Target.Code, collection: null);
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

        FindRequestedVariant();
        CompletePreparation();
    }

    private void OnItemsFailed(object? sender, RequestFailedEventArgs eventArgs)
    {
        Fail(eventArgs.Exception);
    }
}

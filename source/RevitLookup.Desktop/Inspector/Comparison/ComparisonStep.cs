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
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Comparison.Shares;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Represents a set of objects with the values of their common members.
/// </summary>
/// <remarks>The list, the table, and the charts show the same values.</remarks>
internal sealed partial class ComparisonStep : InspectorStep
{
    /// <summary>
    ///     The number of the objects that Revit reads without a command of a person.
    /// </summary>
    /// <remarks>
    ///     A person waits for a result with attention <see href="https://www.nngroup.com/articles/response-times-3-important-limits/">about 10 seconds</see>.
    ///     The add-in and the window require 0.4 ms for an object, therefore the calls of Revit for an object can take 1.6 ms.
    /// </remarks>
    public const int ObjectLimit = 5_000;

    /// <summary>
    ///     The number of the bars in a card.
    /// </summary>
    private const int BarCount = 6;

    private readonly HashSet<string> _collapsedGroups = [];
    private readonly ComparisonOptions _comparisonOptions;
    private readonly SettingsFile<GeneralSettings> _generalSettings;
    private readonly ObjectReader _objectReader;
    private readonly ChartBoard _overviewCharts;
    private readonly OpenObjects _openObjects;
    private readonly MemberListOptions _options;
    private readonly SettingsFile<PinnedMembers> _pinnedMembers;
    private readonly ComparisonReader _reader;
    private readonly RevitSession _session;
    private readonly ItemsTarget _target;
    private readonly TimeProvider _timeProvider;
    private readonly UpdateThrottle _updates;
    private CancellationTokenSource _commands = new();
    private TaskCompletionSource? _firstValues;
    private bool _isObjectSearch;
    private bool _isReadingAll;
    private IReadOnlyList<ComparedRow> _members = [];

    /// <summary>
    ///     The objects in the order of the table, or <see langword="null" /> if the values or the order changed.
    /// </summary>
    private ItemRow[]? _orderedRows;

    /// <summary>
    ///     The description of the set, or <see langword="null" /> if the values or the layout changed.
    /// </summary>
    private SetOverview? _overview;

    /// <summary>
    ///     The values before the last refresh, or <see langword="null" /> if Revit returned all current ones.
    /// </summary>
    private ObjectComparison? _previousComparison;

    private IReadOnlyList<string> _receivedIds = [];
    private ItemRow[] _rows = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ComparisonStep" /> class.
    /// </summary>
    /// <param name="target">The set.</param>
    /// <param name="objectReader">The reader of the objects.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="comparisonOptions">The layout and the filter of the sets.</param>
    /// <param name="options">The filter and the order of the members.</param>
    /// <param name="pinnedMembers">The members that are first.</param>
    /// <param name="generalSettings">The settings with the number of digits.</param>
    /// <param name="session">The connection with Revit.</param>
    /// <param name="timeProvider">The clock of the delays.</param>
    public ComparisonStep(ItemsTarget target, ObjectReader objectReader, OpenObjects openObjects, ComparisonOptions comparisonOptions, MemberListOptions options, SettingsFile<PinnedMembers> pinnedMembers, SettingsFile<GeneralSettings> generalSettings, RevitSession session, TimeProvider timeProvider) : base(target, openObjects)
    {
        _target = target;
        _objectReader = objectReader;
        _openObjects = openObjects;
        _comparisonOptions = comparisonOptions;
        _options = options;
        _pinnedMembers = pinnedMembers;
        _generalSettings = generalSettings;
        _session = session;
        _timeProvider = timeProvider;
        _reader = new ComparisonReader(objectReader, timeProvider) { Comparison = new ObjectComparison(0) };
        _reader.RowsRead += OnReaderRowsRead;
        _reader.Failed += OnReaderFailed;
        _updates = new UpdateThrottle(timeProvider, ShowValues);
        _isObjectSearch = Layout is ComparisonLayout.Table;
        Charts = new ChartBoard(this, BarCount);
        _overviewCharts = new ChartBoard(this, ComparedRow.VisibleShareCount);
    }

    /// <summary>
    ///     An event that is raised when a person selects a branch of the set in a chart.
    /// </summary>
    public event EventHandler<ObjectGroup>? BranchOpened;

    /// <summary>
    ///     An event that is raised when the collection contains the parameters of an element.
    /// </summary>
    public event EventHandler<ParametersTarget>? ParametersFound;

    /// <summary>
    ///     Gets the values of the objects.
    /// </summary>
    public ObjectComparison Comparison => _reader.Comparison;

    /// <summary>
    ///     Gets the layout of the set.
    /// </summary>
    public ComparisonLayout Layout => _comparisonOptions.Layout;

    /// <summary>
    ///     Gets the members that the table shows as columns.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<ComparedRow> Columns { get; private set; } = [];

    /// <summary>
    ///     Gets the members that a person can select as columns.
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<ComparedRow> AvailableColumns { get; private set; } = [];

    /// <summary>
    ///     Gets the objects in the order of the table, or an empty list in another layout.
    /// </summary>
    public IReadOnlyList<ItemRow> Objects => Rows as IReadOnlyList<ItemRow> ?? [];

    /// <summary>
    ///     Gets the charts of the set.
    /// </summary>
    public ChartBoard Charts { get; }

    /// <summary>
    ///     Gets the description of the set for the pane at the right of the members.
    /// </summary>
    /// <remarks>The search and the selected kind of the members don't change the description.</remarks>
    public SetOverview Overview => _overview ??= CreateOverview();

    /// <summary>
    ///     Gets the meanings of the length of a bar.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMeasures))]
    public partial IReadOnlyList<ChartMeasure> Measures { get; private set; } = [ChartMeasure.ObjectCount];

    /// <summary>
    ///     Gets or sets the selected meaning of the length of a bar.
    /// </summary>
    [ObservableProperty]
    public partial ChartMeasure? SelectedMeasure { get; set; } = ChartMeasure.ObjectCount;

    /// <summary>
    ///     Gets a value indicating whether a person can select the meaning of the length of a bar.
    /// </summary>
    public bool HasMeasures => Measures.Count > 1 && Charts.HasMeasuredBars;

    /// <summary>
    ///     Gets or sets the scroll position of the table for the return to the step.
    /// </summary>
    public double TableOffset { get; set; }

    /// <summary>
    ///     Gets the order of the objects in the table, or <see langword="null" /> for the order of the set.
    /// </summary>
    public RowOrder? Order { get; private set; }

    /// <summary>
    ///     Gets or sets the member in the current cell of the table, or <see langword="null" /> for the name of the object.
    /// </summary>
    /// <remarks>If one object is selected, the command Copy Value copies only this value.</remarks>
    public ComparedRow? CurrentMember { get; set; }

    /// <summary>
    ///     Gets a value indicating whether Revit reads the objects of the set.
    /// </summary>
    [ObservableProperty]
    public partial bool IsReading { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether <see cref="ReadAll" /> reads more objects.
    /// </summary>
    [ObservableProperty]
    public partial bool CanReadAll { get; private set; }

    /// <summary>
    ///     Gets the number of digits after the point that the settings select, or <see langword="null" /> for all digits.
    /// </summary>
    public int? DecimalDigitCount => _generalSettings.Current.DecimalDigitCount;

    /// <inheritdoc />
    public override string SearchPrompt => Layout is ComparisonLayout.Table ? "Search objects" : _options.SelectedKind.SearchPrompt;

    /// <inheritdoc />
    public override string EmptyText => Layout switch
    {
        ComparisonLayout.Table => "No objects found",
        ComparisonLayout.Charts => "Nothing to show",
        _ => _options.SelectedKind.EmptyText
    };

    /// <inheritdoc />
    public override bool CanShowAll => SearchText.Length > 0 || _options.SelectedKind != _options.Kinds[0] || Layout is ComparisonLayout.List;

    /// <inheritdoc />
    public override string CountText => string.Empty;

    /// <inheritdoc />
    public override bool CanCancel => IsLoading || _reader.HasUnreadRows;

    /// <inheritdoc />
    /// <remarks>The window waits for all values of a small set, because the first ones describe only a part of it.</remarks>
    protected override bool HasUnreadVisibleRows => _reader.HasUnreadRows || _reader.HasUnreadVisibleRows;

    /// <inheritdoc />
    public override void Arrange()
    {
        UpdatePins();

        var members = _members.Where(member => _options.Contains(member) && IsInLayout(member)).ToArray();

        // The window shows the numbers of the previous object until Revit returns the first values
        if (IsVisible && IsLoaded)
        {
            foreach (var kind in _options.Kinds)
            {
                kind.Count = members.Count(kind.Contains);
            }
        }

        var groups = new MemberArrangement(_options, _options.SelectedKind, _pinnedMembers.Current).CreateGroups(members.Where(_options.SelectedKind.Contains).ToArray()).ToArray();
        ComparedRow[] arrangedMembers = [..groups.SelectMany(group => group.Members)];

        switch (Layout)
        {
            case ComparisonLayout.Table:
                ShowColumns(arrangedMembers);
                Show(GetTableRows());
                break;
            case ComparisonLayout.Charts:
                ShowMeasures(arrangedMembers);
                Charts.Update(arrangedMembers, Groups, SelectedMeasure ?? ChartMeasure.ObjectCount);
                OnPropertyChanged(nameof(HasMeasures));
                Show([..Charts.Cards.Where(card => card.Name.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase))]);
                break;
            default:
                Show([..CreateGroupRows(groups)]);
                MeasureNames(arrangedMembers.Select(member => member.Name));
                break;
        }

        OnPropertyChanged(nameof(SearchPrompt));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(CanShowAll));
    }

    /// <summary>
    ///     Applies the layout that a person selected.
    /// </summary>
    public void ChangeLayout()
    {
        var wasObjectSearch = _isObjectSearch;
        _isObjectSearch = Layout is ComparisonLayout.Table;
        SelectedRow = null;
        _overview = null;
        OnPropertyChanged(nameof(Layout));

        // The table searches objects, and the other layouts search members
        if (SearchText.Length > 0 && wasObjectSearch != _isObjectSearch)
        {
            SearchText = string.Empty;
        }
        else
        {
            Arrange();
        }

        if (State is StepState.Open)
        {
            ReadVisibleRows();
        }
    }

    /// <inheritdoc />
    public override void Start()
    {
        if (!IsVisible)
        {
            UpdateStatus();
        }

        if (HasContent)
        {
            _updates.Restart();
        }
        else
        {
            _updates.Start();
        }

        base.Start();

        // The window can show the step before all values arrive
        if (IsLoaded && CanCancel)
        {
            _updates.Report(isComplete: false);
        }
    }

    /// <inheritdoc />
    public override void Cancel()
    {
        _reader.SetQueue([]);
        _isReadingAll = false;

        // A person sees the values that arrived before the cancellation
        _updates.Update();
    }

    /// <inheritdoc />
    public override void CancelCommands()
    {
        _commands.Cancel();
        _commands = new CancellationTokenSource();
    }

    /// <inheritdoc />
    public override void ShowAll()
    {
        _options.SelectedKind = _options.Kinds[0];
        _comparisonOptions.HasCommonValues = true;
        base.ShowAll();
    }

    /// <summary>
    ///     Reads the objects above <see cref="ObjectLimit" />.
    /// </summary>
    public void ReadAll()
    {
        _isReadingAll = true;
        _reader.SetQueue(CreateQueue());
        UpdateStatus();
    }

    /// <summary>
    ///     Sorts the objects in the table.
    /// </summary>
    /// <param name="order">The order, or <see langword="null" /> for the order of the set.</param>
    public void Sort(RowOrder? order)
    {
        if (order == Order)
        {
            return;
        }

        Order = order;
        _orderedRows = null;
        Arrange();
    }

    /// <summary>
    ///     Determines whether the table has a column for a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if the table shows the member; otherwise, <see langword="false" />.</returns>
    public bool IsColumn(ComparedRow member)
    {
        return _comparisonOptions.Columns.FindChoice(member.Values.Key) ?? (member.IsPinned || (_comparisonOptions.HasCommonValues || member.Values.IsDifferent) && !HasObjectNames(member.Values));
    }

    /// <summary>
    ///     Shows or hides a member in the table.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="isVisible"><see langword="true" /> to show the member; <see langword="false" /> to hide it.</param>
    public void ChooseColumn(ComparedRow member, bool isVisible)
    {
        _comparisonOptions.ChooseColumn(member.Values.Key, isVisible);
    }

    /// <summary>
    ///     Opens a branch of the set in the tree.
    /// </summary>
    /// <param name="group">The branch.</param>
    public void OpenBranch(ObjectGroup group)
    {
        BranchOpened?.Invoke(this, group);
    }

    /// <summary>
    ///     Opens the selected objects as a set.
    /// </summary>
    /// <param name="isNewWindow"><see langword="true" /> to open the objects in a new window; otherwise, <see langword="false" />.</param>
    public void OpenSelection(bool isNewWindow)
    {
        var rows = GetSelectedRows<ItemRow>();
        OpenObjects(rows, string.Create(CultureInfo.InvariantCulture, $"{rows.Count:N0} objects"), Comparison, isNewWindow);
    }

    /// <summary>
    ///     Finds a value of an object.
    /// </summary>
    /// <param name="row">The object.</param>
    /// <param name="member">The member.</param>
    /// <returns>The value, or <see langword="null" /> if Revit hasn't returned it.</returns>
    /// <remarks>After a refresh, an object has its previous values until Revit returns the current ones.</remarks>
    public ValueShare? FindValue(ItemRow row, ComparedRow member)
    {
        return Comparison.Find(row.Index, member.Values.Key) ?? (_previousComparison is { } previousComparison && !Comparison.IsRead(row.Index) ? previousComparison.Find(row.Index, member.Values.Key) : null);
    }

    /// <summary>
    ///     Shows the numbers with the digits that the settings select.
    /// </summary>
    public void UpdateNumbers()
    {
        foreach (var member in _members)
        {
            member.Update();
        }

        if (Layout is ComparisonLayout.Charts)
        {
            Arrange();
        }

        _overview = null;
        OnPropertyChanged(nameof(Comparison));
    }

    /// <summary>
    ///     Pins or unpins a member for each object.
    /// </summary>
    /// <param name="member">The member.</param>
    public void TogglePin(ComparedRow member)
    {
        _pinnedMembers.Update(pinnedMembers => pinnedMembers.Toggle(member));
    }

    /// <summary>
    ///     Opens the objects that have one of several values.
    /// </summary>
    /// <param name="member">The member with the values.</param>
    /// <param name="values">The values.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the objects in a new window; otherwise, <see langword="false" />.</param>
    public void Filter(ComparedRow member, ValueGroup values, bool isNewWindow)
    {
        // The members show the previous values for some time after a refresh
        var comparison = Comparison.Find(member.Values.Key) == member.Values ? Comparison : _previousComparison!;
        var shareIndexes = values.ShareIndexes.ToHashSet();
        var rows = _rows.Where(row => comparison.IsRead(row.Index) && shareIndexes.Contains(member.Values.GetShareIndex(row.Index))).ToArray();

        OpenObjects(rows, string.Create(CultureInfo.InvariantCulture, $"{member.Name}: {values.Text} ({rows.Length:N0})"), comparison, isNewWindow);
    }

    /// <summary>
    ///     Opens the objects that have the same value as an object.
    /// </summary>
    /// <param name="member">The member with the value.</param>
    /// <param name="value">The value.</param>
    public void FilterByValue(ComparedRow member, ValueShare value)
    {
        Filter(member, new ValueGroup { Text = member.Distribution.FormatShare(value), ObjectCount = value.ObjectCount, ShareIndexes = [member.Values.Shares.Index().First(share => share.Item == value).Index] }, isNewWindow: false);
    }

    /// <summary>
    ///     Opens the value that all objects have.
    /// </summary>
    /// <param name="member">The member with the value.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the value in a new window; otherwise, <see langword="false" />.</param>
    public void OpenCommonValue(ComparedRow member, bool isNewWindow)
    {
        SelectedRow = member;

        if (_rows.FirstOrDefault(row => Comparison.IsRead(row.Index)) is { } row)
        {
            _ = OpenValueAsync(row, member, hasObject: false, isNewWindow);
        }
    }

    /// <summary>
    ///     Opens the value of an object together with the object.
    /// </summary>
    /// <param name="row">The object.</param>
    /// <param name="member">The member with the value.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the value in a new window; otherwise, <see langword="false" />.</param>
    public void OpenValue(ItemRow row, ComparedRow member, bool isNewWindow)
    {
        SelectedRow = row;
        _ = OpenValueAsync(row, member, hasObject: true, isNewWindow);
    }

    /// <inheritdoc />
    public override CopyOptions GetCopyOptions(IReadOnlyList<InspectedObject> objects)
    {
        return SelectedRow switch
        {
            ItemRow => ObjectCopier.GetOptions(CreateCopiedObjects()) is var options ? options with { Formats = [CopyFormat.Value, ..options.Formats], MainFormat = CopyFormat.Value } : CopyOptions.Empty,
            ComparedRow => new CopyOptions { Formats = [CopyFormat.Value, CopyFormat.MemberName, CopyFormat.NameAndValue], RowCount = SelectedRows.Count, ObjectCount = 0, MainFormat = CopyFormat.Value },
            _ => CopyOptions.Empty
        };
    }

    /// <inheritdoc />
    public override async Task<string> CreateCopyTextAsync(CopyFormat format, CancellationToken cancellationToken)
    {
        if (SelectedRow is ComparedRow)
        {
            return ComparisonCopier.Create(format, GetSelectedRows<ComparedRow>());
        }

        var rows = GetSelectedRows<ItemRow>();
        await _reader.ReadUnreadAsync(rows, cancellationToken);

        var copier = new ComparisonCopier(Comparison, Columns, _objectReader);

        return format switch
        {
            CopyFormat.Value when rows is [var row] && CurrentMember is { } member => await copier.ReadTextAsync(row, member, cancellationToken),
            CopyFormat.Value => await copier.CreateAsync(rows, cancellationToken),
            _ => await new ObjectCopier(_objectReader).CreateAsync(format, CreateCopiedObjects(), cancellationToken)
        };
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<InspectedObject>> DescribeSelectionAsync(bool includesUnread, CancellationToken cancellationToken)
    {
        var rows = GetSelectedRows<ItemRow>();

        return rows is [{ CanOpen: true } row] ? await _objectReader.DescribeAsync([row.ObjectId], cancellationToken) : await DescribeAsync(rows, includesUnread, cancellationToken);
    }

    /// <summary>
    ///     Reads the descriptions of all objects of the set, on which the commands of Revit act without selected rows.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the objects.
    /// </returns>
    public Task<IReadOnlyList<InspectedObject>> DescribeObjectsAsync(CancellationToken cancellationToken)
    {
        return DescribeAsync(_rows, includesUnread: true, cancellationToken);
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        base.Dispose();
        _updates.Stop();
        _commands.Cancel();
        _commands.Dispose();
        _openObjects.Release(_receivedIds);
    }

    /// <inheritdoc />
    protected override async Task LoadAsync(CancellationToken cancellationToken)
    {
        switch (_target)
        {
            case CollectionTarget collection:
                await LoadItemsAsync(collection, cancellationToken);
                break;
            case SelectionTarget selection when _rows.Length == 0:
                ShowRows(selection.SelectedIds, selection.Comparison);
                break;
        }

        var firstValues = new TaskCompletionSource();
        _firstValues = firstValues;
        _reader.SetQueue(CreateQueue());
        ReadVisibleRows();

        if (!_reader.HasUnreadRows)
        {
            ShowValues();
        }

        await firstValues.Task.WaitAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override void ReadVisibleRows()
    {
        _reader.SetVisibleRows(Layout is ComparisonLayout.Table ? [..VisibleRows.OfType<ItemRow>()] : []);
    }

    /// <inheritdoc />
    protected override void StopReading()
    {
        _reader.Stop();
    }

    /// <inheritdoc />
    protected override void MarkUnread()
    {
        _updates.Start();
        _previousComparison = Comparison;
        _reader.Comparison = new ObjectComparison(_rows.Length);

        foreach (var row in _rows)
        {
            row.MarkUnread();
        }
    }

    private async Task LoadItemsAsync(CollectionTarget collection, CancellationToken cancellationToken)
    {
        var itemIds = await _objectReader.GetItemsAsync(collection.ObjectId, cancellationToken);
        var previousIds = _receivedIds;
        _receivedIds = itemIds;

        if (!IsLoaded && collection.Element is not null && collection.CreateParameters(await _objectReader.GetParametersAsync(collection.ObjectId, cancellationToken)) is { } target)
        {
            ParametersFound?.Invoke(this, target);
            cancellationToken.ThrowIfCancellationRequested();
        }

        ShowRows(itemIds, comparison: null);
        _openObjects.Release(previousIds);
    }

    private void ShowRows(IReadOnlyList<string> objectIds, ObjectComparison? comparison)
    {
        var previousRows = _rows.Length == objectIds.Count ? _rows : [];
        if (previousRows.Length == 0)
        {
            _previousComparison = null;
        }

        _rows = objectIds.Select((objectId, index) => new ItemRow(index, objectId, index < previousRows.Length ? previousRows[index].Content : null, Open)).ToArray();
        _orderedRows = null;
        _reader.Comparison = comparison ?? new ObjectComparison(_rows.Length);

        foreach (var row in _rows)
        {
            if (Comparison.GetObject(row.Index) is { } inspectedObject)
            {
                row.Show(inspectedObject);
            }
        }

        if (SelectedRow is ItemRow selectedRow)
        {
            SelectedRow = selectedRow.Index < previousRows.Length ? _rows[selectedRow.Index] : null;
        }
    }

    private ItemRow[] CreateQueue()
    {
        var rows = ComparisonReader.Spread(_rows);

        return (_isReadingAll ? rows : rows.Take(ObjectLimit)).ToArray();
    }

    private void Open(ItemRow row, bool isNewWindow)
    {
        SelectedRow = row;
        OpenTarget(CreateTarget(row), isNewWindow);
    }

    private ObjectTarget CreateTarget(ItemRow row)
    {
        // Only the objects of a collection have a path
        var isCollection = _target is CollectionTarget;

        return new ObjectTarget
        {
            ObjectId = row.ObjectId,
            Name = row.Item is { } item ? InspectorTarget.GetName(item) : row.Name,
            DocumentId = row.Item?.Element?.DocumentId,
            Code = isCollection ? Target.Code?.CreateItem(row.Index, collection: null) : null,
            HasPath = isCollection && Target.HasPath
        };
    }

    private async Task OpenValueAsync(ItemRow row, ComparedRow member, bool hasObject, bool isNewWindow)
    {
        if (row.Item is not { } item)
        {
            return;
        }

        var cancellationToken = _commands.Token;
        var documentId = item.Element?.DocumentId;
        var valueIds = Array.Empty<string>();

        try
        {
            var value = (await _objectReader.ReadAsync(row.ObjectId, [member.Path], cancellationToken))[0];
            valueIds = value.Value?.ObjectId is { } valueId ? [valueId] : [];
            var target = InspectorTarget.Create(value, code: null, CopiedObject.Create(item, _session, documentId, hasPath: false, source: null));

            if (target is null)
            {
                var inspectedObject = await _objectReader.OpenAsync($"{item.Path}.{member.Path}", documentId, cancellationToken);
                valueIds = [inspectedObject.ObjectId];
                target = new ObjectTarget { ObjectId = inspectedObject.ObjectId, Name = member.Name };
            }

            target = target with { DocumentId = documentId };
            OpenTargets(hasObject ? [CreateTarget(row), target] : [target], isNewWindow);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Fail(exception);
        }

        _openObjects.Release(valueIds);
    }

    private void ShowValues()
    {
        if (Comparison.ReadCount > 0 || !_reader.HasUnreadRows)
        {
            ShowMembers();
            CompleteLoading();
            _firstValues?.TrySetResult();
        }

        // The objects move only once, because a person can read the table before the end
        if (!_reader.HasUnreadRows)
        {
            _previousComparison = null;
            _orderedRows = null;
        }

        Arrange();
        UpdateStatus();
        _overview = null;
        OnPropertyChanged(nameof(Comparison));
    }

    private void ShowMembers()
    {
        var knownMembers = _members.ToDictionary(member => member.Values.Key);

        foreach (var values in Comparison.Members)
        {
            knownMembers.GetValueOrDefault(values.Key)?.Show(values);
        }

        _members = [..Comparison.Members.Select(values => knownMembers.GetValueOrDefault(values.Key) ?? new ComparedRow(this, values))];
    }

    private SetOverview CreateOverview()
    {
        var groups = new MemberArrangement(_options, _options.Kinds[0], _pinnedMembers.Current).CreateGroups(_members.Where(_options.Contains).ToArray());
        _overviewCharts.Update([..groups.SelectMany(group => group.Members)], Groups, ChartMeasure.ObjectCount);
        var commonObject = Comparison.FindCommonObject();
        var hasCharts = Layout is not ComparisonLayout.Charts && _overviewCharts.Cards.Count > 0;

        return new SetOverview
        {
            Name = Target.Name,
            Type = commonObject?.Type,
            Summary = commonObject?.Summary,
            Charts = hasCharts ? [.._overviewCharts.Cards.Take(SetOverview.ChartCount)] : [],
            CommonMemberCount = _overviewCharts.CommonMemberCount,
            UniqueMembers = _overviewCharts.UniqueMembers,
            ShowChartsCommand = hasCharts ? ShowChartsCommand : null
        };
    }

    [RelayCommand]
    private void ShowCharts()
    {
        _comparisonOptions.Layout = ComparisonLayout.Charts;
    }

    private IReadOnlyList<ObjectGroup> Groups => (_target as SelectionTarget)?.Groups ?? [];

    private bool IsInLayout(ComparedRow member)
    {
        return Layout switch
        {
            // The filter contains the members of the hidden columns, and a board of charts describes the members without a chart
            ComparisonLayout.Table or ComparisonLayout.Charts => true,
            _ => _comparisonOptions.HasCommonValues || member.Values.IsDifferent || member.IsPinned
        };
    }

    private void OpenObjects(IReadOnlyList<ItemRow> rows, string name, ObjectComparison comparison, bool isNewWindow)
    {
        switch (rows)
        {
            case []:
                return;
            case [{ Item: { } item } row]:
                OpenTarget(new ObjectTarget { ObjectId = row.ObjectId, Name = InspectorTarget.GetName(item) }, isNewWindow);
                return;
        }

        // The objects of a part can have more common members than the whole set
        var canReuse = !comparison.HasOtherMembers && rows.All(row => comparison.IsRead(row.Index));

        OpenTarget(new SelectionTarget
        {
            SelectedIds = [..rows.Select(row => row.ObjectId)],
            Name = name,
            IsFiltered = true,
            Comparison = canReuse ? comparison.CreateSubset([..rows.Select(row => row.Index)]) : null
        }, isNewWindow);
    }

    private void ShowMeasures(IReadOnlyList<ComparedRow> members)
    {
        ChartMeasure[] measures = [ChartMeasure.ObjectCount, ..members.Where(member => ChartMeasure.IsQuantity(member.Values)).Select(member => new ChartMeasure(member.Values))];
        var selectedKey = SelectedMeasure?.Member?.Key;

        if (!measures.SequenceEqual(Measures))
        {
            Measures = measures;
        }

        SelectedMeasure = Measures.FirstOrDefault(measure => measure.Member?.Key == selectedKey) ?? Measures[0];
    }

    partial void OnSelectedMeasureChanged(ChartMeasure? value)
    {
        if (value is not null && Layout is ComparisonLayout.Charts)
        {
            Arrange();
        }
    }

    /// <summary>
    ///     Determines whether a column of a member repeats the names in the first column.
    /// </summary>
    private bool HasObjectNames(ComparedMember member)
    {
        return Comparison.ReadCount > 0 && _rows.Where(row => Comparison.IsRead(row.Index)).All(row => Comparison.Find(row.Index, member.Key)?.Text == row.Name);
    }

    private void ShowColumns(IReadOnlyList<ComparedRow> members)
    {
        var columns = _comparisonOptions.Columns.Arrange(members.Where(IsColumn));

        if (!members.SequenceEqual(AvailableColumns))
        {
            AvailableColumns = members;
        }

        if (columns.SequenceEqual(Columns))
        {
            return;
        }

        Columns = columns;

        foreach (var member in members)
        {
            member.UpdateColumn();
        }
    }

    private IReadOnlyList<ItemRow> GetTableRows()
    {
        _orderedRows ??= Order is { } order ? order.Sort(_rows, Comparison) : _rows;

        return SearchText.Length == 0 ? _orderedRows : _orderedRows.Where(row => row.Contains(SearchText)).ToArray();
    }

    private IEnumerable<InspectorRow> CreateGroupRows(IEnumerable<(string Name, IReadOnlyList<ComparedRow> Members)> groups)
    {
        foreach (var (name, members) in groups)
        {
            var foundMembers = SearchText.Length == 0 ? members : members.Where(IsFound).ToArray();
            if (foundMembers.Count == 0)
            {
                continue;
            }

            var isExpanded = SearchText.Length > 0 || !_collapsedGroups.Contains(name);
            yield return new GroupRow(name, foundMembers.Count, isExpanded, ToggleGroup);

            foreach (var member in isExpanded ? foundMembers : [])
            {
                yield return member;
            }
        }
    }

    private bool IsFound(ComparedRow member)
    {
        return Contains(member.Name) || Contains(member.Declaration.Identifier) || member.Values.Shares.Any(share => Contains(share.Text));

        bool Contains(string? text)
        {
            return text?.Contains(SearchText, StringComparison.CurrentCultureIgnoreCase) is true;
        }
    }

    private void ToggleGroup(GroupRow group)
    {
        if (!_collapsedGroups.Remove(group.Name))
        {
            _collapsedGroups.Add(group.Name);
        }

        Arrange();
    }

    private void UpdatePins()
    {
        var pinnedMembers = _pinnedMembers.Current.Find(_members).ToHashSet();

        foreach (var member in _members)
        {
            member.IsPinned = pinnedMembers.Contains(member);
        }
    }

    private void UpdateStatus()
    {
        var unreadCount = _rows.Count(row => row.IsUnread);
        IsReading = CanCancel;
        CanReadAll = !IsReading && unreadCount > 0;
        Status = unreadCount == 0 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"{_rows.Length - unreadCount:N0} of {_rows.Length:N0} objects read");
    }

    private IReadOnlyList<CopiedObject> CreateCopiedObjects()
    {
        var isCollection = _target is CollectionTarget;

        return ItemList.CreateCopiedObjects(GetSelectedRows<ItemRow>(), _session, DocumentId, isCollection && Target.HasPath, isCollection ? Target.Code : null, collection: null);
    }

    private async Task<IReadOnlyList<InspectedObject>> DescribeAsync(IReadOnlyList<ItemRow> rows, bool includesUnread, CancellationToken cancellationToken)
    {
        // The reading of the values continues independently, and it requires the state of the rows
        var unreadRows = includesUnread ? rows.Where(row => row.Item is null).Select(row => new ItemRow(row.Index, row.ObjectId, content: null, Open)).ToArray() : [];
        await new ItemReader(_objectReader, _timeProvider).ReadUnreadAsync(unreadRows, cancellationToken);
        var descriptions = unreadRows.Where(row => row.Item is not null).ToDictionary(row => row.Index, row => row.Item!);

        return [..rows.Select(row => row.Item ?? descriptions.GetValueOrDefault(row.Index)).OfType<InspectedObject>()];
    }

    private void OnReaderRowsRead(object? sender, EventArgs eventArgs)
    {
        if (IsVisible)
        {
            _updates.Report(isComplete: !_reader.HasUnreadRows);
        }
        else
        {
            ShowValues();
        }

        CompletePreparation();
    }

    private void OnReaderFailed(object? sender, Exception exception)
    {
        Fail(exception);
    }
}

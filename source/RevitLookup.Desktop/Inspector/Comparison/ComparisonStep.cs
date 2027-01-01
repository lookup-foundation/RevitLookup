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

using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;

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

    private readonly ComparisonClipboardFormatter _clipboardFormatter;
    private readonly RequestCancellation _commands = new();
    private readonly ComparisonState _comparisonState;
    private readonly SettingsFile<GeneralSettings> _generalSettings;
    private readonly RowGroups _groups;
    private readonly ComparisonNavigator _navigator;
    private readonly MemberWriter _memberWriter;
    private readonly ObjectReader _objectReader;
    private readonly OpenObjects _openObjects;
    private readonly ChartBoard _overviewCharts;
    private readonly MemberListState _memberListState;
    private readonly SettingsFile<PinnedMembers> _pinnedMembers;
    private readonly ComparisonReader _reader;
    private readonly ContentThrottle _throttle;
    private readonly ValueObjectReader? _valueReader;
    private TaskCompletionSource? _firstValues;
    private bool _hasOutdatedQuantities;
    private bool _isObjectSearch;
    private bool _isReadingAll;
    private InspectedObject? _requestedVariant;
    private IReadOnlyList<ComparedMemberRow> _members = [];

    /// <summary>
    ///     The description of the set, or <see langword="null" /> if the values or the layout changed.
    /// </summary>
    private SetOverview? _overview;

    /// <summary>
    ///     The values that <see cref="Comparison" /> replaced, or <see langword="null" /> if Revit returned all current ones.
    /// </summary>
    private ObjectComparison? _previousComparison;

    /// <summary>
    ///     The objects whose values Revit reads without the scrolling of the table.
    /// </summary>
    private ItemRow[] _queue = [];

    private IReadOnlyList<string> _receivedIds = [];
    private ItemRow[] _rows = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ComparisonStep" /> class.
    /// </summary>
    /// <param name="target">The set.</param>
    /// <param name="objectReader">The reader of the objects.</param>
    /// <param name="memberWriter">The writer of the new values.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="comparisonState">The layout and the filter of the sets.</param>
    /// <param name="memberListState">The filter and the order of the members.</param>
    /// <param name="pinnedMembers">The members that are first.</param>
    /// <param name="generalSettings">The settings with the number of digits.</param>
    /// <param name="session">The connection with Revit.</param>
    /// <param name="timeProvider">The clock of the delays.</param>
    public ComparisonStep(ItemsTarget target, ObjectReader objectReader, MemberWriter memberWriter, OpenObjects openObjects, ComparisonState comparisonState, MemberListState memberListState, SettingsFile<PinnedMembers> pinnedMembers, SettingsFile<GeneralSettings> generalSettings, RevitSession session, TimeProvider timeProvider) : base(target, openObjects, timeProvider)
    {
        _objectReader = objectReader;
        _memberWriter = memberWriter;
        _openObjects = openObjects;
        _comparisonState = comparisonState;
        _memberListState = memberListState;
        _pinnedMembers = pinnedMembers;
        _generalSettings = generalSettings;
        _groups = new RowGroups(this);
        _navigator = new ComparisonNavigator(target, objectReader, openObjects, session);
        _reader = new ComparisonReader(objectReader, timeProvider) { Comparison = new ObjectComparison(0) };
        _reader.RowsRead += OnReaderRowsRead;
        _reader.Failed += OnReaderFailed;
        _throttle = new ContentThrottle(timeProvider, ShowValues);
        _isObjectSearch = Layout is ComparisonLayout.Table;
        Charts = new ChartBoard(this, BarCount);
        _overviewCharts = new ChartBoard(this, ComparedMemberRow.VisibleValueCount);
        Table = new ObjectTable(this, comparisonState);
        _clipboardFormatter = new ComparisonClipboardFormatter(target, Table, _reader, objectReader, session);
        _valueReader = target is ValuesTarget values ? new ValueObjectReader(values, objectReader, openObjects, timeProvider) : null;
    }

    /// <summary>
    ///     An event that is raised when a person selects a branch of the set in a chart.
    /// </summary>
    public event EventHandler<BranchOpenedEventArgs>? BranchOpened;

    /// <summary>
    ///     An event that is raised when the collection contains the parameters of an element.
    /// </summary>
    public event EventHandler<ParametersFoundEventArgs>? ParametersFound;

    /// <summary>
    ///     Gets the values that the window shows.
    /// </summary>
    /// <remarks>The next values replace them after the first response.</remarks>
    public ObjectComparison Comparison { get; private set; } = new(0);

    /// <summary>
    ///     Gets the layout of the set.
    /// </summary>
    public ComparisonLayout Layout => _comparisonState.Layout;

    /// <summary>
    ///     Gets the objects in the order of the table, or an empty list in another layout.
    /// </summary>
    public IReadOnlyList<ItemRow> Objects => Rows as IReadOnlyList<ItemRow> ?? [];

    /// <summary>
    ///     Gets the order of the objects and the columns of the table.
    /// </summary>
    public ObjectTable Table { get; }

    /// <summary>
    ///     Gets the charts of the set.
    /// </summary>
    public ChartBoard Charts { get; }

    /// <summary>
    ///     Gets the description of the set for the pane at the right of the members.
    /// </summary>
    /// <remarks>
    ///     <para>The search and the selected kind of the members don't change the description.</para>
    ///     <para>In the layout <see cref="ComparisonLayout.Charts" />, the description has no charts.</para>
    /// </remarks>
    public SetOverview Overview
    {
        get
        {
            var overview = _overview ??= CreateOverview();

            return Layout is ComparisonLayout.Charts ? overview with { Charts = [], ShowChartsCommand = null } : overview;
        }
    }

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
    ///     Gets a value indicating whether a person selects the kind of the members.
    /// </summary>
    public bool HasKinds => Parameters is null;

    /// <summary>
    ///     Gets the number of the objects that Revit can't return.
    /// </summary>
    public int UnreadableCount => _rows.Count(static row => row.Failure is not null);

    /// <summary>
    ///     Gets the number of digits after the point that the settings select, or <see langword="null" /> for all digits.
    /// </summary>
    public int? DecimalDigitCount => _generalSettings.Current.DecimalDigitCount;

    /// <inheritdoc />
    public override string SearchPrompt => Layout is ComparisonLayout.Table ? "Search objects" : SelectedKind.SearchPrompt;

    /// <inheritdoc />
    public override string EmptyText => Layout switch
    {
        ComparisonLayout.Table => CanShowAll ? "No objects found" : "No items",
        ComparisonLayout.Charts => "Nothing to show",
        _ => SelectedKind.EmptyText
    };

    /// <inheritdoc />
    public override bool CanShowAll => SearchText.Length > 0 || HasKinds && _memberListState.SelectedKind != _memberListState.Kinds[0] || Layout is ComparisonLayout.List && !_comparisonState.HasCommonValues;

    /// <inheritdoc />
    /// <remarks>The list of the kinds shows the number of the members.</remarks>
    public override string CountText => !HasKinds && HasList ? RowNoun.Parameter.Format(_members.Count) : string.Empty;

    /// <inheritdoc />
    public override bool CanCancel => IsLoading || _reader.HasUnreadRows;

    /// <inheritdoc />
    // ReSharper disable once ConvertToAutoPropertyWithPrivateSetter
    public override bool HasOutdatedQuantities => _hasOutdatedQuantities;

    /// <inheritdoc />
    /// <remarks>A row of the table has a fixed height.</remarks>
    protected override bool HasVisibleReason => base.HasVisibleReason && Layout is not ComparisonLayout.Table;

    /// <inheritdoc />
    /// <remarks>The window waits for all values of a small set, because the first ones describe only a part of it.</remarks>
    protected override bool HasUnreadVisibleRows => _reader.HasUnreadRows || _reader.HasUnreadVisibleRows;

    /// <inheritdoc />
    public override void Arrange()
    {
        ReadAdditionalMembers();
        UpdatePins();

        var members = GetListedMembers();
        UpdateCounts(members);

        var groups = new MemberArrangement(_memberListState, SelectedKind, _pinnedMembers.Current).CreateGroups(members.Where(SelectedKind.Contains).ToArray()).ToArray();
        ComparedMemberRow[] arrangedMembers = [..groups.SelectMany(group => group.Members)];

        switch (Layout)
        {
            case ComparisonLayout.Table:
                Table.ShowColumns(arrangedMembers);
                Show(Table.Find(SearchText));
                break;
            case ComparisonLayout.Charts:
                Charts.ShowMeasures(arrangedMembers);
                Charts.Update(arrangedMembers, Groups);
                Show([..Charts.Cards.Where(card => SearchText.Length == 0 || card.IsFound(SearchText))]);
                break;
            default:
                Show([..CreateRows(groups)]);
                MeasureNames(arrangedMembers.Select(member => member.Name));
                break;
        }

        OnPropertyChanged(nameof(SearchPrompt));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(CanShowAll));
    }

    /// <summary>
    ///     Selects a variant in the table when Revit returns it.
    /// </summary>
    /// <param name="variant">The variant that Revit returned for a path.</param>
    public void Find(InspectedObject variant)
    {
        _requestedVariant = variant;
        FindRequestedVariant();
    }

    /// <summary>
    ///     Applies the layout that a person selected.
    /// </summary>
    public void ChangeLayout()
    {
        var wasObjectSearch = _isObjectSearch;

        foreach (var member in _members)
        {
            member.Editor?.Cancel();
        }

        _isObjectSearch = Layout is ComparisonLayout.Table;
        SelectedRow = null;
        OnPropertyChanged(nameof(Layout));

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
            _throttle.Restart();
        }
        else
        {
            _throttle.Start();
        }

        base.Start();
        FindRequestedVariant();

        if (IsLoaded && CanCancel)
        {
            _throttle.Report(isComplete: false);
        }
    }

    /// <inheritdoc />
    public override void Cancel()
    {
        _isReadingAll = false;

        if (_reader.Comparison.ReadCount == 0)
        {
            ReadQueue([]);
            _throttle.Stop();
            CancelReading();
            UpdateStatus();
            return;
        }

        ReadQueue([.._queue.Where(static row => !row.IsUnread)]);

        _throttle.Update();
    }

    /// <inheritdoc />
    public override void CancelCommands()
    {
        _commands.Restart();
    }

    /// <inheritdoc />
    public override void ShowAll()
    {
        if (HasKinds)
        {
            _memberListState.SelectedKind = _memberListState.Kinds[0];
        }

        _comparisonState.HasCommonValues = true;
        base.ShowAll();
    }

    /// <summary>
    ///     Reads the objects above <see cref="ObjectLimit" />.
    /// </summary>
    public void ReadAll()
    {
        _isReadingAll = true;
        ReadQueue(CreateQueue());
        UpdateStatus();
    }

    /// <inheritdoc />
    public override void ReadQuantities()
    {
        RemoveTargetValues();

        if (Failure is not null || _reader is { HasUnreadRows: false, Comparison.HasQuantities: false })
        {
            return;
        }

        _hasOutdatedQuantities = IsLoaded;
        ReadValuesAgain();
    }

    /// <summary>
    ///     Opens a branch of the set in the tree.
    /// </summary>
    /// <param name="group">The branch.</param>
    public void OpenBranch(ObjectGroup group)
    {
        BranchOpened?.Invoke(this, new BranchOpenedEventArgs(group));
    }

    /// <summary>
    ///     Opens the selected objects as a set.
    /// </summary>
    /// <param name="isNewWindow"><see langword="true" /> to open the objects in a new window; otherwise, <see langword="false" />.</param>
    public void OpenSelection(bool isNewWindow)
    {
        var rows = GetSelectedRows<ItemRow>();
        OpenPart(rows, string.Create(CultureInfo.InvariantCulture, $"{rows.Count:N0} objects"), _reader.Comparison, isNewWindow);
    }

    /// <summary>
    ///     Opens a part of the objects.
    /// </summary>
    /// <param name="name">The name of the part.</param>
    /// <param name="contains">The function that determines whether the part contains the object with an index.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the objects in a new window; otherwise, <see langword="false" />.</param>
    public void OpenPart(string name, Func<int, bool> contains, bool isNewWindow)
    {
        var rows = _rows.Where(row => contains(row.Index)).ToArray();
        OpenPart(rows, string.Create(CultureInfo.InvariantCulture, $"{name} ({rows.Length:N0})"), Comparison, isNewWindow);
    }

    /// <summary>
    ///     Finds a value of an object.
    /// </summary>
    /// <param name="row">The object.</param>
    /// <param name="member">The member.</param>
    /// <returns>The value, or <see langword="null" /> if Revit hasn't returned it.</returns>
    /// <remarks>After a refresh, an object has its previous values until Revit returns the current ones.</remarks>
    public ValueFrequency? FindValue(ItemRow row, ComparedMemberRow member)
    {
        var comparison = Comparison.IsRead(row.Index) ? Comparison : _previousComparison;

        return comparison?.Find(row.Index, member.Values.Key);
    }

    /// <inheritdoc />
    public override void UpdateNumbers()
    {
        foreach (var row in _rows)
        {
            row.UpdateNumbers(DecimalDigitCount);
        }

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
    ///     Shows the field that changes the values of a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>In the table, the change applies to the selected objects. In the list, it applies to all objects.</remarks>
    public async Task EditAsync(ComparedMemberRow member)
    {
        var rows = GetEditedRows();
        var readRows = rows.Where(row => Comparison.IsRead(row.Index)).ToArray();

        if (State is StepState.Replaced || !member.CanEdit || readRows.Length == 0)
        {
            return;
        }

        var cancellationToken = _commands.Token;
        var values = member.Values.CreateSubset([..readRows.Select(row => row.Index)], [..Enumerable.Range(0, readRows.Length)]);
        var editedRow = Layout is ComparisonLayout.Table ? SelectedRow as ItemRow : null;

        try
        {
            var firstMember = values.Frequencies[0].Member;
            var text = values.HasOneValue ? await ReadTextAsync(readRows[0], firstMember, cancellationToken) : null;
            var placeholder = values.IsDifferent ? new Distribution(values, DecimalDigitCount).CountText : firstMember.Value?.Text;

            member.Show(CreateEditor(firstMember, text, placeholder, (newText, token) => WriteAsync(member, [..rows.Select(row => (row, firstMember.AddUnit(newText, _generalSettings.Current.UnitSystem)))], token)));
            member.Editor!.Closed += (_, _) => Table.EditedRow = null;
            Table.EditedRow = editedRow;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    /// <summary>
    ///     Writes the values that the objects had before the first change in the window.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task RestoreAsync(ComparedMemberRow member)
    {
        return WriteAsync(member, FindOriginalTexts(member), CancellationToken.None);
    }

    /// <summary>
    ///     Finds the objects on which the commands act and whose values differ from the ones before the first change in the window.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The texts that write the previous values again.</returns>
    public IReadOnlyList<(ItemRow Row, string Text)> FindOriginalTexts(ComparedMemberRow member)
    {
        return member.OriginalTexts is { Count: > 0 } originalTexts
            ? [..GetEditedRows().Where(row => originalTexts.TryGetValue(row.Index, out var text) && Comparison.Find(row.Index, member.Values.Key) is { } value && value.Member.EditedText != text).Select(row => (row, originalTexts[row.Index]))]
            : [];
    }

    /// <summary>
    ///     Pins or unpins a member for each object.
    /// </summary>
    /// <param name="member">The member.</param>
    public void TogglePin(ComparedMemberRow member)
    {
        _pinnedMembers.Update(pinnedMembers => pinnedMembers.Toggle(member));
    }

    /// <summary>
    ///     Opens the objects that have one of several values.
    /// </summary>
    /// <param name="member">The member with the values.</param>
    /// <param name="values">The values.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the objects in a new window; otherwise, <see langword="false" />.</param>
    public void Filter(ComparedMemberRow member, ValueGroup values, bool isNewWindow)
    {
        Filter(member, Comparison, values, isNewWindow);
    }

    /// <summary>
    ///     Creates the function that opens the objects with one of several values.
    /// </summary>
    /// <param name="member">The member with the values.</param>
    /// <param name="values">The values.</param>
    /// <returns>The function, or <see langword="null" /> if every object of the set has one of the values. The argument is <see langword="true" /> for a new window.</returns>
    public Action<bool>? CreateFilter(ComparedMemberRow member, ValueGroup values)
    {
        return values.ObjectCount < Comparison.ObjectCount ? isNewWindow => Filter(member, values, isNewWindow) : null;
    }

    /// <summary>
    ///     Opens the objects that have the same value as an object.
    /// </summary>
    /// <param name="member">The member with the value.</param>
    /// <param name="value">The value.</param>
    public void FilterByValue(ComparedMemberRow member, ValueFrequency value)
    {
        var comparison = Comparison.Find(member.Values.Key)!.Frequencies.Contains(value) ? Comparison : _previousComparison!;
        var valueIndex = comparison.Find(member.Values.Key)!.Frequencies.Index().First(frequency => frequency.Item == value).Index;

        Filter(member, comparison, new ValueGroup { Text = member.Distribution.FormatValue(value), ObjectCount = value.ObjectCount, ValueIndexes = [valueIndex] }, isNewWindow: false);
    }

    /// <summary>
    ///     Opens the values of all objects.
    /// </summary>
    /// <param name="member">The member with the values.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the values in a new window; otherwise, <see langword="false" />.</param>
    /// <remarks>
    ///     <para>If the objects have the same value, the next step is this value. Otherwise, the next step is the set of the different objects.</para>
    ///     <para>The parameters of several elements open as a comparison of the parameters.</para>
    /// </remarks>
    public void OpenValues(ComparedMemberRow member, bool isNewWindow)
    {
        SelectedRow = member;

        var values = member.Values;
        ItemRow[] owners = [.._rows.Where(row => Comparison.IsRead(row.Index) && values.Frequencies[values.GetValueIndex(row.Index)] is var value && (values.HasObjects ? value.HasObjects : value.CanOpen))];

        if (owners.Length > 0)
        {
            var isSame = owners.Select(row => values.GetValueIndex(row.Index)).Distinct().ToArray() is [var valueIndex] && values.Frequencies[valueIndex].IsSame;
            _ = isSame ? OpenValueAsync(owners[0], member, hasObject: false, isNewWindow) : OpenValuesAsync(owners, member, isNewWindow);
        }
    }

    /// <summary>
    ///     Opens the value of an object together with the object.
    /// </summary>
    /// <param name="row">The object.</param>
    /// <param name="member">The member with the value.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the value in a new window; otherwise, <see langword="false" />.</param>
    public void OpenValue(ItemRow row, ComparedMemberRow member, bool isNewWindow)
    {
        SelectedRow = row;
        _ = OpenValueAsync(row, member, hasObject: true, isNewWindow);
    }

    /// <inheritdoc />
    public override CopyChoices GetCopyChoices(IReadOnlyList<InspectedObject> objects)
    {
        return SelectedRow switch
        {
            ItemRow => _clipboardFormatter.GetChoices(GetSelectedRows<ItemRow>()),
            ComparedMemberRow => ComparisonClipboardFormatter.GetMemberChoices(SelectedRows.Count),
            _ => CopyChoices.Empty
        };
    }

    /// <inheritdoc />
    public override async Task<string> CreateCopyTextAsync(CopyFormat format, CancellationToken cancellationToken)
    {
        return SelectedRow is ComparedMemberRow ? ComparisonClipboardFormatter.Create(format, GetSelectedRows<ComparedMemberRow>()) : await _clipboardFormatter.CreateAsync(format, GetSelectedRows<ItemRow>(), cancellationToken);
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<InspectedObject>> DescribeSelectionAsync(bool includesUnread, CancellationToken cancellationToken)
    {
        var rows = GetSelectedRows<ItemRow>();

        return rows is [{ CanOpen: true } row] ? await _objectReader.DescribeAsync([row.ObjectId], cancellationToken) : await _reader.DescribeAsync(rows, includesUnread, cancellationToken);
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        base.Dispose();
        _throttle.Stop();
        _commands.Dispose();
        _openObjects.Release(_receivedIds);
    }

    /// <inheritdoc />
    protected override async Task LoadAsync(CancellationToken cancellationToken)
    {
        switch (Target)
        {
            case CollectionTarget or ValuesTarget:
                await LoadItemsAsync(cancellationToken);
                break;
            case SelectionTarget selection when _rows.Length == 0:
                ShowRows(selection.SelectedIds, selection.Comparison);
                break;
        }

        var firstValues = new TaskCompletionSource();
        _firstValues = firstValues;
        ReadQueue(CreateQueue());
        ReadVisibleRows();

        if (!_reader.HasUnreadRows)
        {
            ShowValues();
        }

        await firstValues.Task.WaitAsync(cancellationToken);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(PropertyChangedEventArgs eventArgs)
    {
        base.OnPropertyChanged(eventArgs);

        if (eventArgs.PropertyName is nameof(Failure))
        {
            if (Failure is not null)
            {
                ReadQueue([]);
                _throttle.Stop();
            }

            UpdateCounts(GetListedMembers());
            UpdateStatus();
        }
        else if (eventArgs.PropertyName is nameof(IsPending) && IsLoaded && !IsLoading)
        {
            UpdateStatus();
        }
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
        _throttle.Start();
        RemoveTargetValues();
        MarkValuesUnread();
    }

    private ComparedMemberRow[] GetListedMembers()
    {
        return [.._members.Where(member => _memberListState.Contains(member) && IsInLayout(member))];
    }

    private void UpdateCounts(IReadOnlyList<ComparedMemberRow> members)
    {
        if (HasKinds && IsVisible)
        {
            _memberListState.UpdateCounts(HasList ? members : null);
        }
    }

    private void ReadAdditionalMembers()
    {
        if (!_reader.Comparison.Contains(ComparedMembers) && _rows.Length > 0 && Failure is null)
        {
            RemoveTargetValues();
            ReadValuesAgain();
        }
    }

    private void ReadValuesAgain()
    {
        _reader.Stop();
        ReadQueue([.._queue.Union(_rows.Where(static row => !row.IsUnread))]);
        MarkValuesUnread();

        if (State is StepState.Open or StepState.Preparing)
        {
            _throttle.Start();
            ReadVisibleRows();
            UpdateStatus();
        }
    }

    private void MarkValuesUnread()
    {
        _reader.Comparison = CreateComparison();

        foreach (var row in _rows)
        {
            row.MarkUnread();
        }
    }

    private ObjectComparison CreateComparison()
    {
        return new ObjectComparison(_rows.Length) { Filter = ComparedMembers };
    }

    private void RemoveTargetValues()
    {
        if (Target is SelectionTarget { Comparison: not null } selection)
        {
            Target = selection with { Comparison = null };
        }
    }

    private async Task LoadItemsAsync(CancellationToken cancellationToken)
    {
        var items = _valueReader is null ? await _objectReader.GetItemsAsync(Target.ObjectIds[0], cancellationToken) : await _valueReader.ReadAsync(ShowReadCount, cancellationToken);
        var itemIds = items.ObjectIds;
        var previousIds = _receivedIds;
        _receivedIds = itemIds;

        if (!IsLoaded && Target is CollectionTarget { Element: not null } collection && collection.CreateParameters(await _objectReader.GetParametersAsync(collection.ObjectId, cancellationToken)) is { } target)
        {
            ParametersFound?.Invoke(this, new ParametersFoundEventArgs(target));
            cancellationToken.ThrowIfCancellationRequested();
        }

        ShowRows(itemIds, comparison: null);
        _openObjects.Release(previousIds);
        Target = Target is ValuesTarget values ? values.CreateCounted(itemIds.Count) : Target;
    }

    private void ShowRows(IReadOnlyList<string> objectIds, ObjectComparison? comparison)
    {
        var previousRows = _rows.Length == objectIds.Count ? _rows : [];
        _rows = objectIds.Select((objectId, index) => new ItemRow(index, objectId, index < previousRows.Length ? previousRows[index].Content : null, Open)).ToArray();
        _reader.Comparison = comparison ?? CreateComparison();

        foreach (var row in _rows)
        {
            if (_reader.Comparison.GetObject(row.Index) is { } inspectedObject)
            {
                row.Show(inspectedObject, DecimalDigitCount);
            }
        }
    }

    private void ReadQueue(ItemRow[] rows)
    {
        _queue = rows;
        _reader.SetQueue(rows);
    }

    private ItemRow[] CreateQueue()
    {
        var rows = ComparisonReader.Spread(_rows);

        return (_isReadingAll ? rows : rows.Take(ObjectLimit)).ToArray();
    }

    private void Open(ItemRow row, bool isNewWindow)
    {
        SelectedRow = row;
        OpenTarget(_navigator.CreateObject(row), isNewWindow);
    }

    private void Filter(ComparedMemberRow member, ObjectComparison comparison, ValueGroup values, bool isNewWindow)
    {
        var comparedMember = comparison.Find(member.Values.Key)!;
        var valueIndexes = values.ValueIndexes.ToHashSet();
        var rows = _rows.Where(row => comparison.IsRead(row.Index) && valueIndexes.Contains(comparedMember.GetValueIndex(row.Index))).ToArray();

        OpenPart(rows, string.Create(CultureInfo.InvariantCulture, $"{member.Name}: {values.Text} ({rows.Length:N0})"), comparison, isNewWindow);
    }

    private void OpenPart(IReadOnlyList<ItemRow> rows, string name, ObjectComparison comparison, bool isNewWindow)
    {
        if (_navigator.CreatePart(rows, name, FindCurrentComparison(comparison)) is { } part)
        {
            OpenTarget(part, isNewWindow);
        }
    }

    private Task OpenValueAsync(ItemRow row, ComparedMemberRow member, bool hasObject, bool isNewWindow)
    {
        return RunCommandAsync(cancellationToken => _navigator.OpenValueAsync(row, member, value => OpenTargets(hasObject ? [_navigator.CreateObject(row), value] : [value], isNewWindow), cancellationToken));
    }

    private Task OpenValuesAsync(ItemRow[] owners, ComparedMemberRow member, bool isNewWindow)
    {
        return RunCommandAsync(async cancellationToken =>
        {
            var parameters = await _navigator.FindParametersAsync(owners[0], member, cancellationToken);
            OpenTarget(parameters.Count == 0 ? ComparisonNavigator.CreateValues(owners, member) : ComparisonNavigator.CreateParameters([.._rows.Where(row => !Comparison.IsRead(row.Index)).Union(owners).OrderBy(row => row.Index)], member, parameters, FindCurrentComparison(Comparison)), isNewWindow);
        });
    }

    private async Task RunCommandAsync(Func<CancellationToken, Task> command)
    {
        var cancellationToken = _commands.Token;

        try
        {
            await command.Invoke(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Fail(exception);
        }
    }

    private ObjectComparison? FindCurrentComparison(ObjectComparison comparison)
    {
        return comparison == _reader.Comparison ? comparison : null;
    }

    private ItemRow[] GetEditedRows()
    {
        IEnumerable<ItemRow> rows = Layout is ComparisonLayout.Table ? GetSelectedRows<ItemRow>() : _rows;

        return [..rows.Where(static row => row.Content is not { IsDeleted: true })];
    }

    private async Task<string?> ReadTextAsync(ItemRow row, InspectedMember member, CancellationToken cancellationToken)
    {
        return member.Value is TextValue { IsCut: true } text ? await _objectReader.ReadTextAsync(row.ObjectId, member.Path, text.FullLength, cancellationToken) : member.EditedText;
    }

    private async Task WriteAsync(ComparedMemberRow member, IReadOnlyList<(ItemRow Row, string Text)> changes, CancellationToken cancellationToken)
    {
        if (changes.Count == 0)
        {
            return;
        }

        var objects = await _memberWriter.WriteAsync([..changes.DistinctBy(change => change.Row.ObjectId).Select(change => new MemberChange { ObjectId = change.Row.ObjectId, MemberPath = member.Path, Value = change.Text })], cancellationToken);
        _openObjects.Release(objects.Select(item => item.Members[0].Value?.ObjectId).OfType<string>());

        var membersById = objects.ToDictionary(item => item.ObjectId, item => item.Members[0]);
        var changedMembers = _rows.Where(row => membersById.ContainsKey(row.ObjectId)).ToDictionary(row => row.Index, row => membersById[row.ObjectId]);
        ShowChange(member, changedMembers);
    }

    private void ShowChange(ComparedMemberRow member, IReadOnlyDictionary<int, InspectedMember> changedMembers)
    {
        var key = member.Values.Key;
        var previousMembers = changedMembers.Keys.ToDictionary(objectIndex => objectIndex, objectIndex => Comparison.Find(objectIndex, key)?.Member);

        foreach (var comparison in new[] { Comparison, _reader.Comparison, _previousComparison }.OfType<ObjectComparison>().Distinct())
        {
            comparison.Change(key, changedMembers);
        }

        if (Comparison.Find(key) is not { } values)
        {
            return;
        }

        member.ShowChange(values, previousMembers);
        _overview = null;
        Arrange();
        OnPropertyChanged(nameof(Comparison));
    }

    private void ShowValues()
    {
        if (_firstValues is null)
        {
            return;
        }

        if (FindCommonFailure() is { } failure)
        {
            Fail(failure);
            return;
        }

        if (_reader.Comparison.ReadCount > 0 || !IsLoaded && !_reader.HasUnreadRows || _rows.All(static row => !row.IsUnread))
        {
            ReplaceComparison();
            ShowMembers();
        }

        if (_reader.Comparison.ReadCount > 0 || !_reader.HasUnreadRows)
        {
            CompleteLoading();
            _firstValues?.TrySetResult();
        }

        if (!_reader.HasUnreadRows)
        {
            _previousComparison = null;
            Table.SortAgain();
        }

        Arrange();
        UpdateStatus();
        _overview = null;
        OnPropertyChanged(nameof(Comparison));
        FindRequestedVariant();
    }

    private void FindRequestedVariant()
    {
        if (IsVisible && Layout is ComparisonLayout.Table && _requestedVariant is { } variant && ItemRow.FindVariant(_rows, variant) is { } row)
        {
            _requestedVariant = null;
            ShowRow(row);
        }
    }

    private InspectorFailure? FindCommonFailure()
    {
        if (_queue.Length == 0 || _queue.Any(static row => row.Failure is null))
        {
            return null;
        }

        return _queue.FirstOrDefault(static row => row.Failure != InspectorFailure.ObjectDeleted)?.Failure ?? (Target is SelectionTarget ? InspectorFailure.ObjectsDeleted : null);
    }

    private void ReplaceComparison()
    {
        if (Comparison == _reader.Comparison)
        {
            return;
        }

        var hasSameRows = Comparison.ObjectCount == _reader.Comparison.ObjectCount;

        if (_hasOutdatedQuantities || !hasSameRows)
        {
            _previousComparison = null;
        }
        else if (Comparison.ReadCount >= (_previousComparison?.ReadCount ?? 0))
        {
            _previousComparison = Comparison;
        }

        _hasOutdatedQuantities = false;
        Comparison = _reader.Comparison;
        Table.Show(_rows);

        if (SelectedRow is ItemRow selectedRow)
        {
            SelectedRow = hasSameRows ? _rows[selectedRow.Index] : null;
        }
    }

    private void ShowMembers()
    {
        var knownMembers = _members.ToDictionary(member => member.Values.Key);

        ComparedMember[] members = [..Comparison.Members.Where(values => Parameters is null || Parameters.Contains(values.Key))];

        foreach (var values in members)
        {
            knownMembers.GetValueOrDefault(values.Key)?.Show(values);
        }

        _members = [..members.Select(values => knownMembers.GetValueOrDefault(values.Key) ?? new ComparedMemberRow(this, values))];
        OnPropertyChanged(nameof(CountText));
    }

    private SetOverview CreateOverview()
    {
        var groups = new MemberArrangement(_memberListState, _memberListState.Kinds[0], _pinnedMembers.Current).CreateGroups(_members.Where(_memberListState.Contains).ToArray());
        _overviewCharts.Update([..groups.SelectMany(group => group.Members)], Groups);
        var signature = (Target as SelectionTarget)?.Signature;
        var commonObject = signature is null ? Comparison.FindCommonObject() : null;

        return new SetOverview
        {
            Name = Target.Name,
            Signature = signature,
            Type = commonObject?.Type,
            Summary = commonObject?.Summary,
            Charts = [.._overviewCharts.Cards.Take(SetOverview.ChartCount)],
            CommonMembers = _overviewCharts.CommonMembers,
            UniqueMembers = _overviewCharts.UniqueMembers,
            ShowChartsCommand = _overviewCharts.Cards.Count > 0 ? ShowChartsCommand : null
        };
    }

    [RelayCommand]
    private void ShowCharts()
    {
        _comparisonState.Layout = ComparisonLayout.Charts;
    }

    private IReadOnlySet<MemberKey>? Parameters => (Target as SelectionTarget)?.Parameters;

    private MemberFilter ComparedMembers => HasKinds ? _memberListState.ComparedMembers : new MemberFilter();

    private MemberKindFilter SelectedKind => HasKinds ? _memberListState.SelectedKind : MemberKindFilter.OnlyParameters;

    private IReadOnlyList<ObjectGroup> Groups => (Target as SelectionTarget)?.Groups ?? [];

    private bool IsInLayout(ComparedMemberRow member)
    {
        return Layout switch
        {
            ComparisonLayout.Table or ComparisonLayout.Charts => true,
            _ => _comparisonState.HasCommonValues || member.Values.IsDifferent || member.IsPinned
        };
    }

    private IEnumerable<InspectorRow> CreateRows(IEnumerable<(string Name, IReadOnlyList<ComparedMemberRow> Members)> groups)
    {
        return groups.Select(group => group with { Members = SearchText.Length == 0 ? group.Members : [..group.Members.Where(member => member.IsFound(SearchText))] }).Where(group => group.Members.Count > 0).SelectMany(group => _groups.Create(group.Name, group.Members));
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
        var unreadCount = Failure is null ? _rows.Count(row => row.IsUnread) : 0;
        IsReading = CanCancel;
        CanReadAll = !IsReading && unreadCount > 0;

        if (unreadCount > 0)
        {
            ShowReadCount(_rows.Length - unreadCount - UnreadableCount, _rows.Length);
        }
        else
        {
            Status = Failure is null && UnreadableCount > 0 ? string.Create(CultureInfo.InvariantCulture, $"{UnreadableCount:N0} of {_rows.Length:N0} objects not read") : string.Empty;
        }
    }

    private void OnReaderRowsRead(object? sender, EventArgs eventArgs)
    {
        if (IsVisible)
        {
            _throttle.Report(isComplete: !_reader.HasUnreadRows);
        }
        else
        {
            ShowValues();
        }

        CompletePreparation();
    }

    private void OnReaderFailed(object? sender, RequestFailedEventArgs eventArgs)
    {
        Fail(eventArgs.Exception);
    }
}

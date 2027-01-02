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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Represents a set of objects with the values of their common members.
/// </summary>
/// <remarks>The list, the table, and the charts show the same values.</remarks>
internal sealed partial class ComparisonStep : MemberListStep
{
    /// <summary>
    ///     The number of the bars in a card.
    /// </summary>
    private const int BarCount = 6;

    private readonly ComparisonClipboardFormatter _clipboardFormatter;
    private readonly ComparisonState _comparisonState;
    private readonly ComparisonEditor _editor;
    private readonly OpenObjects _openObjects;
    private readonly ComparisonCharts _overviewCharts;
    private readonly MemberListState _memberListState;
    private readonly ItemsTargetReader _targetReader;
    private readonly ContentThrottle _throttle;
    private TaskCompletionSource? _firstValues;
    private bool _isObjectSearch;
    private InspectedObject? _requestedVariant;
    private IReadOnlyList<ComparedMemberRow> _members = [];

    /// <summary>
    ///     The description of the set, or <see langword="null" /> if the values or the layout changed.
    /// </summary>
    private SetOverview? _overview;

    private IReadOnlyList<string> _receivedIds = [];

    /// <summary>
    ///     The positions of the members that the layout shows until Revit returns all objects, because the values of the previous set were different.
    /// </summary>
    private Dictionary<MemberKey, int> _retainedMembers = [];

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
    public ComparisonStep(ItemsTarget target, ObjectReader objectReader, MemberWriter memberWriter, OpenObjects openObjects, ComparisonState comparisonState, MemberListState memberListState, SettingsFile<PinnedMembers> pinnedMembers, SettingsFile<GeneralSettings> generalSettings, RevitSession session, TimeProvider timeProvider) : base(target, openObjects, memberListState, pinnedMembers, generalSettings, timeProvider)
    {
        _openObjects = openObjects;
        _comparisonState = comparisonState;
        _memberListState = memberListState;
        ComparedObjects = new ComparedObjects(objectReader, timeProvider, Open);
        ComparedObjects.RowsRead += OnComparedObjectsRowsRead;
        ComparedObjects.Failed += OnReaderFailed;
        Navigator = new ComparisonNavigator(target, ComparedObjects, objectReader, openObjects, session, OpenTargets);
        _editor = new ComparisonEditor(ComparedObjects, objectReader, memberWriter, openObjects, generalSettings);
        _throttle = new ContentThrottle(timeProvider, ShowValues);
        _isObjectSearch = Layout is ComparisonLayout.Table;
        Charts = new ComparisonCharts(this, BarCount);
        _overviewCharts = new ComparisonCharts(this, ComparedMemberRow.VisibleValueCount);
        Table = new ObjectTable(this, comparisonState);
        _clipboardFormatter = new ComparisonClipboardFormatter(target, Table, ComparedObjects, objectReader, session);
        _targetReader = new ItemsTargetReader(target, objectReader, openObjects, timeProvider);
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
    ///     Gets the objects of the set.
    /// </summary>
    public ComparedObjects ComparedObjects { get; }

    /// <summary>
    ///     Gets the commands that open the objects, the parts, and the values of the set.
    /// </summary>
    public ComparisonNavigator Navigator { get; }

    /// <summary>
    ///     Gets the values that the window shows.
    /// </summary>
    /// <remarks>The next values replace them after the first response.</remarks>
    public ObjectComparison Comparison => ComparedObjects.Comparison;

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
    public ComparisonCharts Charts { get; }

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

    /// <inheritdoc />
    public override string SearchPrompt => Layout is ComparisonLayout.Table ? "Search objects" : base.SearchPrompt;

    /// <inheritdoc />
    public override string EmptyText => Layout switch
    {
        ComparisonLayout.Table => CanShowAll ? "No objects found" : "No items",
        _ when HasNoCommonMembers => "No common members",
        ComparisonLayout.Charts => "Nothing to show",
        _ => base.EmptyText
    };

    /// <inheritdoc />
    public override string? EmptyDescription => HasNoCommonMembers ? "Select objects of the same class to compare" : null;

    /// <inheritdoc />
    public override bool CanShowAll => !HasNoCommonMembers && (base.CanShowAll || Layout is ComparisonLayout.List && !_comparisonState.HasCommonValues);

    /// <inheritdoc />
    /// <remarks>In the table, the current cell has the value.</remarks>
    public override MemberRowBase? EditableMember => SelectedRow is ItemRow row && Table.CurrentMember is { } member && ComparedObjects.FindValue(row, member) is { Member.HasEditedText: true } ? member : base.EditableMember;

    /// <inheritdoc />
    public override bool CanCancel => IsLoading || ComparedObjects.HasUnreadRows;

    /// <inheritdoc />
    /// <remarks>
    ///     The rows of the previous set appear before the first response. The charts require the values.
    ///     The next objects can add rows to an empty list. After a refresh, its message remains until the first response.
    /// </remarks>
    public override bool IsPending => base.IsPending && (Rows.Count == 0 || Layout is ComparisonLayout.Charts) || Rows.Count == 0 && Comparison == ComparedObjects.NextComparison && ComparedObjects.HasUnreadRows;

    /// <inheritdoc />
    public override bool HasOutdatedQuantities => ComparedObjects.HasOutdatedQuantities;

    /// <inheritdoc />
    protected override IReadOnlyList<MemberRowBase> Members => _members;

    /// <inheritdoc />
    /// <remarks>A row of the table has a fixed height.</remarks>
    protected override bool HasVisibleReason => base.HasVisibleReason && Layout is not ComparisonLayout.Table;

    /// <inheritdoc />
    /// <remarks>The window waits for all values of a small set, because the first ones describe only a part of it.</remarks>
    protected override bool HasUnreadVisibleRows => ComparedObjects.HasUnreadRows || ComparedObjects.HasUnreadVisibleRows;

    /// <inheritdoc />
    public override void UpdateRows()
    {
        ReadAdditionalMembers();
        UpdatePins();

        var members = GetListedMembers();
        UpdateCounts(members);

        var groups = CreateGroups(members.Where(SelectedKind.Contains).ToArray()).ToArray();
        ComparedMemberRow[] groupedMembers = [..groups.SelectMany(group => group.Members)];

        switch (Layout)
        {
            case ComparisonLayout.Table:
                Table.ShowColumns(groupedMembers);
                Show(Table.Find(SearchText));
                break;
            case ComparisonLayout.Charts:
                Charts.ShowMeasures(groupedMembers);
                Charts.Update(groupedMembers, Groups);
                Show([..Charts.Cards.Where(card => SearchText.Length == 0 || card.Matches(SearchText))]);
                break;
            default:
                Show([..CreateRows(groups)]);
                MeasureNames(groupedMembers.Select(member => member.Name));
                break;
        }

        OnPropertyChanged(nameof(IsPending));
        OnPropertyChanged(nameof(SearchPrompt));
        OnPropertyChanged(nameof(EmptyText));
        OnPropertyChanged(nameof(CanShowAll));
    }

    /// <summary>
    ///     Shows the members and the order of another set until Revit returns the objects.
    /// </summary>
    /// <param name="previousSet">The visible set.</param>
    /// <remarks>A member that the objects don't have in common disappears after the response that shows it. The members with one value disappear together after the reading.</remarks>
    public void RetainMembers(ComparisonStep previousSet)
    {
        _retainedMembers = previousSet.FindDifferentMembers();
        _members = [..previousSet._members.Select(member => new ComparedMemberRow(this, member.Values.CreateUnread(Target.ObjectIds.Count)))];
        Table.Sort(previousSet.Table.Order);
        UpdateRows();
    }

    /// <summary>
    ///     Finds the position of a member that the layout shows until Revit returns all objects, also if the returned ones have the same value.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The position among the members of the previous set, or <see langword="null" /> if only the values determine whether the layout shows the member.</returns>
    public int? FindRetainedPosition(ComparedMemberRow member)
    {
        return _retainedMembers.TryGetValue(member.Values.Key, out var position) ? position : null;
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
        _retainedMembers = [];
        SelectedRow = null;
        OnPropertyChanged(nameof(Layout));

        if (SearchText.Length > 0 && wasObjectSearch != _isObjectSearch)
        {
            SearchText = string.Empty;
        }
        else
        {
            UpdateRows();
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
        if (ComparedObjects.Cancel())
        {
            _throttle.Update();
            return;
        }

        _throttle.Stop();
        CancelReading();
        UpdateStatus();
    }

    /// <inheritdoc />
    public override void ShowAll()
    {
        _comparisonState.HasCommonValues = true;
        base.ShowAll();
    }

    /// <summary>
    ///     Reads the objects that Revit reads only after a command of a person.
    /// </summary>
    public void ReadAll()
    {
        ComparedObjects.ReadAll();
        UpdateStatus();
    }

    /// <inheritdoc />
    public override void ReadQuantities()
    {
        RemoveTargetValues();

        if (Failure is not null || ComparedObjects is { HasUnreadRows: false, NextComparison.HasQuantities: false })
        {
            return;
        }

        ComparedObjects.HasOutdatedQuantities = IsLoaded;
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
        Navigator.OpenObjects(GetSelectedRows<ItemRow>(), isNewWindow);
    }

    /// <inheritdoc />
    public override void UpdateNumbers()
    {
        ComparedObjects.UpdateNumbers();

        foreach (var member in _members)
        {
            member.Update();
        }

        if (Layout is ComparisonLayout.Charts)
        {
            UpdateRows();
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
        if (State is StepState.Replaced)
        {
            return;
        }

        ItemRow[] rows = [..GetEditedRows()];
        var cancellationToken = CommandToken;
        var editedRow = Layout is ComparisonLayout.Table ? SelectedRow as ItemRow : null;

        try
        {
            if (await _editor.ReadAsync(member, rows, cancellationToken) is not var (editedMember, text, placeholder))
            {
                return;
            }

            member.Show(CreateEditor(editedMember, text, placeholder, async (newText, token) => ShowChange(await _editor.WriteAsync(member, rows, editedMember, newText, token))));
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
    public async Task RestoreAsync(ComparedMemberRow member)
    {
        ShowChange(await _editor.RestoreAsync(member, GetEditedRows()));
    }

    /// <summary>
    ///     Determines whether an object on which the commands act has another value than before the first change in the window.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns><see langword="true" /> if <see cref="RestoreAsync" /> changes a value; otherwise, <see langword="false" />.</returns>
    public bool CanRestore(ComparedMemberRow member)
    {
        return _editor.FindOriginalTexts(member, GetEditedRows()).Count > 0;
    }

    /// <inheritdoc />
    /// <remarks>In the table, the value in the current cell opens before the object.</remarks>
    public override bool TryOpenSelectedRow(bool isNewWindow)
    {
        if (SelectedRow is not ItemRow row)
        {
            return base.TryOpenSelectedRow(isNewWindow);
        }

        Open(row, Table.CurrentMember, isNewWindow);

        return true;
    }

    /// <summary>
    ///     Opens the value in a cell of the table, or the object if the value doesn't open.
    /// </summary>
    /// <param name="row">The object.</param>
    /// <param name="member">The member of the cell, or <see langword="null" /> for the name of the object.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open a new window; otherwise, <see langword="false" />.</param>
    public void Open(ItemRow row, ComparedMemberRow? member, bool isNewWindow)
    {
        if (member is not null && ComparedObjects.FindValue(row, member) is { CanOpen: true })
        {
            OpenValue(row, member, isNewWindow);
        }
        else
        {
            Open(row, isNewWindow);
        }
    }

    /// <summary>
    ///     Opens an object.
    /// </summary>
    /// <param name="row">The object.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the object in a new window; otherwise, <see langword="false" />.</param>
    /// <remarks>An object that Revit couldn't read also opens, and the next step shows the reason.</remarks>
    public void Open(ItemRow row, bool isNewWindow)
    {
        SelectedRow = row;
        Navigator.OpenObject(row, isNewWindow);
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
        _ = RunCommandAsync(cancellationToken => Navigator.OpenValuesAsync(member, isNewWindow, cancellationToken));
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
        _ = RunCommandAsync(cancellationToken => Navigator.OpenValueAsync(row, member, isNewWindow, cancellationToken));
    }

    /// <inheritdoc />
    public override CopyFormats GetCopyFormats(IReadOnlyList<InspectedObject> objects)
    {
        return SelectedRow switch
        {
            ItemRow => _clipboardFormatter.GetFormats(GetSelectedRows<ItemRow>()),
            ComparedMemberRow => ComparisonClipboardFormatter.GetMemberFormats(SelectedRows.Count),
            _ => CopyFormats.Empty
        };
    }

    /// <inheritdoc />
    public override async Task<string> CreateCopyTextAsync(CopyFormat format, CancellationToken cancellationToken)
    {
        return SelectedRow is ComparedMemberRow ? ComparisonClipboardFormatter.Create(format, GetSelectedRows<ComparedMemberRow>()) : await _clipboardFormatter.CreateAsync(format, GetSelectedRows<ItemRow>(), cancellationToken);
    }

    /// <inheritdoc />
    public override Task<IReadOnlyList<InspectedObject>> DescribeSelectionAsync(bool includeUnread, CancellationToken cancellationToken)
    {
        return ComparedObjects.DescribeAsync(GetSelectedRows<ItemRow>(), includeUnread, cancellationToken);
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        base.Dispose();
        _throttle.Stop();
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
            case SelectionTarget selection when ComparedObjects.Rows.Length == 0:
                ComparedObjects.Show(selection.SelectedIds, selection.Comparison, ComparedMembers);

                if (_members.Count > 0)
                {
                    ReplaceComparison();
                    UpdateRows();
                }

                break;
        }

        var firstValues = new TaskCompletionSource();
        _firstValues = firstValues;
        ComparedObjects.Read();
        ReadVisibleRows();

        if (!ComparedObjects.HasUnreadRows)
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
                ComparedObjects.ClearQueue();
                _throttle.Stop();
            }

            UpdateStatus();
        }
        else if (eventArgs.PropertyName is nameof(IsPending) && IsLoaded && !IsLoading)
        {
            UpdateStatus();
        }
    }

    /// <inheritdoc />
    protected override ComparedMemberRow[] GetListedMembers()
    {
        return [.._members.Where(member => _memberListState.Contains(member) && IsInLayout(member))];
    }

    /// <inheritdoc />
    protected override void ReadVisibleRows()
    {
        ComparedObjects.SetVisibleRows(Layout is ComparisonLayout.Table ? [..VisibleRows.OfType<ItemRow>()] : []);
    }

    /// <inheritdoc />
    protected override void StopReading()
    {
        ComparedObjects.Stop();
    }

    /// <inheritdoc />
    protected override void MarkUnread()
    {
        _throttle.Start();
        RemoveTargetValues();
        ComparedObjects.MarkUnread(ComparedMembers);
    }

    private void ReadAdditionalMembers()
    {
        if (!ComparedObjects.NextComparison.Contains(ComparedMembers) && ComparedObjects.Rows.Length > 0 && Failure is null)
        {
            RemoveTargetValues();
            ReadValuesAgain();
        }
    }

    private void ReadValuesAgain()
    {
        ComparedObjects.ReadAgain(ComparedMembers);

        if (State is StepState.Open or StepState.Preparing)
        {
            _throttle.Start();
            ReadVisibleRows();
            UpdateStatus();
        }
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
        var itemIds = (await _targetReader.ReadAsync(ShowReadCount, cancellationToken)).ObjectIds;
        var previousIds = _receivedIds;
        _receivedIds = itemIds;

        if (!IsLoaded && await _targetReader.FindParametersAsync(cancellationToken) is { } parameters)
        {
            ParametersFound?.Invoke(this, new ParametersFoundEventArgs(parameters));
            cancellationToken.ThrowIfCancellationRequested();
        }

        ComparedObjects.Show(itemIds, comparison: null, ComparedMembers);
        _openObjects.Release(previousIds);
        Target = Target.WithCount(itemIds.Count);
    }

    private async Task RunCommandAsync(Func<CancellationToken, Task> command)
    {
        var cancellationToken = CommandToken;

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

    private IEnumerable<ItemRow> GetEditedRows()
    {
        var rows = Layout is ComparisonLayout.Table ? GetSelectedRows<ItemRow>() : ComparedObjects.Rows;

        return rows.Where(static row => row.Content is not { IsDeleted: true });
    }

    private void ShowChange(bool isChanged)
    {
        if (isChanged)
        {
            _overview = null;
            UpdateRows();
            OnPropertyChanged(nameof(Comparison));
        }
    }

    private void ShowValues()
    {
        if (_firstValues is null)
        {
            return;
        }

        if (ComparedObjects.FindCommonFailure() is { } failure && (failure != InspectorFailure.ObjectsDeleted || Target is SelectionTarget))
        {
            Fail(failure);
            return;
        }

        if (ComparedObjects.NextComparison.ReadCount > 0 || !IsLoaded && !ComparedObjects.HasUnreadRows || ComparedObjects.UnreadCount == 0)
        {
            ReplaceComparison();
            ShowMembers();
        }

        if (ComparedObjects.NextComparison.ReadCount > 0 || !ComparedObjects.HasUnreadRows)
        {
            CompleteLoading();
            _firstValues?.TrySetResult();
        }

        if (!ComparedObjects.HasUnreadRows)
        {
            ComparedObjects.RemovePreviousValues();
            _retainedMembers = [];
            Table.SortAgain();
        }

        UpdateRows();
        UpdateStatus();
        _overview = null;
        OnPropertyChanged(nameof(Comparison));
        FindRequestedVariant();
    }

    private void FindRequestedVariant()
    {
        if (IsVisible && Layout is ComparisonLayout.Table && _requestedVariant is { } variant && ItemRow.FindVariant(ComparedObjects.Rows, variant) is { } row)
        {
            _requestedVariant = null;
            ShowRow(row);
        }
    }

    private void ReplaceComparison()
    {
        if (Comparison == ComparedObjects.NextComparison)
        {
            return;
        }

        var hasSameRows = Comparison.ObjectCount == ComparedObjects.NextComparison.ObjectCount;
        ComparedObjects.ShowNextComparison();
        Table.Show(ComparedObjects.Rows);

        if (SelectedRow is ItemRow selectedRow)
        {
            SelectedRow = hasSameRows ? ComparedObjects.Rows[selectedRow.Index] : null;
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
        var groups = CreateGroups(_members.Where(member => !member.IsPending && _memberListState.Contains(member)).ToArray());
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

    private IReadOnlyList<ObjectGroup> Groups => (Target as SelectionTarget)?.Groups ?? [];

    /// <summary>
    ///     Gets a value indicating whether the list and the charts have no rows, because the objects that Revit returned have no common member.
    /// </summary>
    private bool HasNoCommonMembers => Layout is not ComparisonLayout.Table && Comparison is { ReadCount: > 1, Members.Count: 0 };

    private bool IsInLayout(ComparedMemberRow member)
    {
        return Layout switch
        {
            ComparisonLayout.Table or ComparisonLayout.Charts => true,
            _ => _comparisonState.HasCommonValues || member.Values.IsDifferent || member.IsPinned || FindRetainedPosition(member) is not null
        };
    }

    /// <summary>
    ///     Finds the members that the layout shows because of their different values.
    /// </summary>
    private Dictionary<MemberKey, int> FindDifferentMembers()
    {
        var members = Layout switch
        {
            ComparisonLayout.Table => Table.Columns,
            ComparisonLayout.Charts => Charts.Cards.Select(static card => card.Member).OfType<ComparedMemberRow>(),
            _ => _members
        };

        return members.Where(member => member.Values.IsDifferent || FindRetainedPosition(member) is not null).Index().ToDictionary(static item => item.Item.Values.Key, static item => item.Index);
    }

    private void UpdateStatus()
    {
        var unreadCount = Failure is null ? ComparedObjects.UnreadCount : 0;
        IsReading = CanCancel;
        CanReadAll = !IsReading && unreadCount > 0;

        if (unreadCount > 0)
        {
            ShowReadCount(ComparedObjects.Rows.Length - unreadCount - ComparedObjects.UnreadableCount, ComparedObjects.Rows.Length);
        }
        else
        {
            Status = Failure is null && ComparedObjects.UnreadableCount > 0 ? string.Create(CultureInfo.InvariantCulture, $"{ComparedObjects.UnreadableCount:N0} of {ComparedObjects.Rows.Length:N0} objects not read") : string.Empty;
        }
    }

    private void OnComparedObjectsRowsRead(object? sender, EventArgs eventArgs)
    {
        if (IsVisible)
        {
            _throttle.Report(isComplete: !ComparedObjects.HasUnreadRows);
        }
        else
        {
            ShowValues();
        }

        CompletePreparation();
    }
}

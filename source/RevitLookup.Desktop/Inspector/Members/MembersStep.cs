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
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Inspector.Calls;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Editing;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Values;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Represents the members of one object or the parameters that a member of an element returned.
/// </summary>
internal sealed partial class MembersStep : InspectorStep
{
    private const string ItemsGroupName = "Items";

    private readonly SettingsFile<GeneralSettings> _generalSettings;
    private readonly RowGroups _groups;
    private readonly ItemList _items;
    private readonly ILogger _logger;
    private readonly MemberReader _memberReader;
    private readonly MemberTimes _memberTimes;
    private readonly string _objectId;
    private readonly ObjectReader _objectReader;
    private readonly OpenObjects _openObjects;
    private readonly MemberListOptions _options;
    private readonly ParametersTarget? _parameters;
    private readonly SettingsFile<PinnedMembers> _pinnedMembers;
    private readonly RevitSession _session;
    private readonly UpdateThrottle _summaryUpdates;
    private readonly TimeProvider _timeProvider;
    private CancellationTokenSource _commands = new();
    private bool _isDisposed;
    private bool _isPreparingHiddenRows;
    private IReadOnlyList<MemberRow> _members = [];
    private InspectedMember? _requestedMember;

    /// <summary>
    ///     Initializes a new instance of the <see cref="MembersStep" /> class.
    /// </summary>
    /// <param name="target">The object or the parameters.</param>
    /// <param name="objectReader">The requests to Revit.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="options">The filter and the order of the members.</param>
    /// <param name="pinnedMembers">The members that are first in the list of each object.</param>
    /// <param name="generalSettings">The settings with the number of digits.</param>
    /// <param name="memberTimes">The expected times of the members.</param>
    /// <param name="session">The session with the open documents.</param>
    /// <param name="timeProvider">The clock that measures the responses and the delays.</param>
    /// <param name="logger">The logger of the failures.</param>
    public MembersStep(MembersTarget target, ObjectReader objectReader, OpenObjects openObjects, MemberListOptions options, SettingsFile<PinnedMembers> pinnedMembers, SettingsFile<GeneralSettings> generalSettings, MemberTimes memberTimes, RevitSession session, TimeProvider timeProvider, ILogger logger) : base(target, openObjects, timeProvider)
    {
        _objectId = target.ObjectId;
        _parameters = target as ParametersTarget;
        _objectReader = objectReader;
        _openObjects = openObjects;
        _options = options;
        _pinnedMembers = pinnedMembers;
        _session = session;
        _generalSettings = generalSettings;
        _groups = new RowGroups(this);
        _memberTimes = memberTimes;
        _timeProvider = timeProvider;
        _logger = logger;
        _memberReader = new MemberReader(target.ObjectId, objectReader, openObjects, memberTimes);
        _memberReader.RowsRead += OnMemberReaderRowsRead;
        _memberReader.Failed += OnReaderFailed;
        _items = new ItemList(objectReader, openObjects, timeProvider, Open);
        _items.RowsRead += OnItemsRowsRead;
        _items.Failed += OnReaderFailed;
        _summaryUpdates = new UpdateThrottle(timeProvider, UpdateVisibleSummary);
    }

    /// <summary>
    ///     Gets a value indicating whether a person selects the kind of the members.
    /// </summary>
    public bool HasKinds => _parameters is null;

    /// <summary>
    ///     Gets the description of the object, or <see langword="null" /> if Revit hasn't returned it or the list contains parameters.
    /// </summary>
    [ObservableProperty]
    public partial InspectedObject? InspectedObject { get; private set; }

    /// <summary>
    ///     Gets the members that threw an exception.
    /// </summary>
    /// <remarks>The list also contains the members that a filter hides.</remarks>
    [ObservableProperty]
    public partial IReadOnlyList<MemberRow> Failures { get; private set; } = [];

    /// <summary>
    ///     Gets the number of digits after the point, or <see langword="null" /> for all digits.
    /// </summary>
    public int? DecimalDigitCount => _generalSettings.Current.DecimalDigitCount;

    /// <summary>
    ///     Gets or sets a value indicating whether the step reads only the visible members, one after another.
    /// </summary>
    /// <remarks>The tree sends its requests during this time. Revit processes them between the members.</remarks>
    public bool IsYielding
    {
        get;
        set
        {
            var isChanged = value != field;
            field = value;
            _memberReader.IsSequential = value;

            if (isChanged && State is StepState.Open)
            {
                Arrange();
            }
        }
    }

    /// <inheritdoc />
    public override string SearchPrompt => SelectedKind.SearchPrompt;

    /// <inheritdoc />
    public override string EmptyText => SelectedKind.EmptyText;

    /// <inheritdoc />
    public override bool CanShowAll => base.CanShowAll || HasKinds && _options.SelectedKind != _options.Kinds[0];

    /// <inheritdoc />
    public override string CountText => _parameters is not null && HasList ? RowNoun.Parameter.Format(_members.Count) : string.Empty;

    /// <inheritdoc />
    public override bool CanCancel => HasUnreadMembers || _items.HasUnreadRows;

    /// <inheritdoc />
    public override bool HasOutdatedQuantities => _items.HasOutdatedQuantities || ListedMembers.Any(static member => member.HasOutdatedQuantity);

    /// <inheritdoc />
    public override string? DocumentId => InspectedObject?.Element?.DocumentId ?? base.DocumentId;

    /// <inheritdoc />
    public override string? ContentPath => base.ContentPath ?? (_parameters is null ? GetSource()?.Path : null);

    /// <inheritdoc />
    protected override bool HasUnreadVisibleRows => _memberReader.HasUnreadVisibleRows || _items.HasUnreadVisibleRows || _isPreparingHiddenRows && _memberReader.HasUnreadRows;

    private bool HasUnreadMembers => IsLoading || _memberReader.HasUnreadRows || _memberReader.HasUnreadVisibleRows;

    private MemberKindFilter SelectedKind => HasKinds ? _options.SelectedKind : MemberKindFilter.OnlyParameters;

    private IEnumerable<MemberRow> ListedMembers => HasKinds ? _members.Where(_options.Kinds[0].Contains) : _members;

    // The list of one kind contains only the members of this kind
    private bool HasItemRows => SelectedKind.Kind is null;

    /// <summary>
    ///     Gets the members with a measured time.
    /// </summary>
    /// <remarks>
    ///     The list also contains the members that a filter hides.
    ///     While Revit reads the members, the property notifies about a change at most once in <see cref="InspectorViewModel.ReplacementDelay" />.
    /// </remarks>
    public IReadOnlyList<MemberRow> EvaluatedMembers => ListedMembers.Where(member => member.Member.ComputationMilliseconds is not null).ToArray();

    /// <inheritdoc />
    public override void Arrange()
    {
        UpdatePins();

        var members = _members.Where(_options.Contains).ToArray();
        UpdateCounts(members);

        members = members.Where(SelectedKind.Contains).ToArray();

        // The request of the visible rows also contains the fast rows of the queue
        _memberReader.SetQueue(_memberReader.Sort(members.Where(member => member.IsUnread && CanRead(member))).ToArray());

        Show([.. CreateRows(members), .. CreateItemRows()]);
        MeasureNames(members.Select(member => member.Name));
        OnPropertyChanged(nameof(SearchPrompt));

        if (HasItemRows && SearchText.Length > 0)
        {
            _items.ReadAll();
        }
        else
        {
            _items.ReadVisible();
        }
    }

    /// <inheritdoc />
    public override Task PrepareHiddenRowsAsync(CancellationToken cancellationToken)
    {
        _isPreparingHiddenRows = true;
        Arrange();

        return WaitForPreparationAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override void Start()
    {
        if (!IsVisible)
        {
            UpdateSummary();
        }

        if (HasContent)
        {
            _summaryUpdates.Restart();
        }
        else
        {
            _summaryUpdates.Start();
        }

        base.Start();
        FindRequestedMember();
    }

    /// <inheritdoc />
    /// <remarks>The members without values wait for an evaluation.</remarks>
    public override void Cancel()
    {
        CancelReading();

        foreach (var member in ListedMembers)
        {
            member.Skip();
        }

        _items.ReadVisible();
        UpdateSummary();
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
        if (HasKinds)
        {
            _options.SelectedKind = _options.Kinds[0];
        }

        base.ShowAll();
    }

    /// <inheritdoc />
    public override void ReadQuantities()
    {
        // The active requests return the previous units
        _memberReader.Stop();
        _items.MarkQuantitiesUnread();

        foreach (var member in _members)
        {
            member.MarkQuantityUnread();
        }

        if (State is StepState.Open or StepState.Preparing)
        {
            _summaryUpdates.Start();
            Arrange();
            ReadVisibleRows();
        }
    }

    /// <inheritdoc />
    public override void UpdateNumbers()
    {
        foreach (var member in _members)
        {
            member.UpdateNumbers();
        }

        _items.UpdateNumbers();
    }

    /// <summary>
    ///     Opens the value of a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open the value in a new window; otherwise, <see langword="false" />.</param>
    public void Open(MemberRow member, bool isNewWindow)
    {
        SelectedRow = member;

        if (InspectorTarget.Create(member.Member, GetCode(member), GetSource()) is { } target)
        {
            OpenTarget(target with { Path = GetPath(member) }, isNewWindow);
        }
        else if (member.HasValueWithPath)
        {
            _ = OpenPathAsync(member, isNewWindow);
        }
    }

    /// <summary>
    ///     Opens a parameter in place of its value.
    /// </summary>
    /// <param name="parameter">The parameter.</param>
    /// <param name="isNewWindow"><see langword="true" /> to open a new window; otherwise, <see langword="false" />.</param>
    public void OpenParameter(MemberRow parameter, bool isNewWindow)
    {
        SelectedRow = parameter;
        _ = OpenPathAsync(parameter, isNewWindow);
    }

    /// <summary>
    ///     Selects a member when Revit returns the members.
    /// </summary>
    /// <param name="member">The member that Revit returned.</param>
    public void Find(InspectedMember member)
    {
        _requestedMember = member;
        FindRequestedMember();
    }

    /// <inheritdoc />
    public override CopyOptions GetCopyOptions(IReadOnlyList<InspectedObject> objects)
    {
        return SelectedRow switch
        {
            ItemRow => ObjectCopier.GetOptions(CreateCopiedItems()),
            MemberRow when CreateMemberCopier() is { } copier => copier.GetOptions(GetSelectedRows<MemberRow>(), objects),
            _ => CopyOptions.Empty
        };
    }

    /// <inheritdoc />
    /// <remarks>The JSON contains the open object with the selected members.</remarks>
    public override async Task<string> CreateCopyTextAsync(CopyFormat format, CancellationToken cancellationToken)
    {
        if (SelectedRow is ItemRow)
        {
            await _items.ReadAsync(GetSelectedRows<ItemRow>(), cancellationToken);

            return await new ObjectCopier(_objectReader).CreateAsync(format, CreateCopiedItems(), cancellationToken);
        }

        if (HasKinds && InspectedObject is null)
        {
            await LoadObjectAsync(cancellationToken);
        }

        return CreateMemberCopier() is { } copier ? await copier.CreateAsync(format, GetSelectedRows<MemberRow>(), cancellationToken) : string.Empty;
    }

    /// <inheritdoc />
    public override async Task<IReadOnlyList<InspectedObject>> DescribeSelectionAsync(bool includesUnread, CancellationToken cancellationToken)
    {
        if (SelectedRow is ItemRow)
        {
            return await _items.DescribeAsync(GetSelectedRows<ItemRow>(), includesUnread, cancellationToken);
        }

        var valueIds = MemberCopier.GetObjectIds(GetSelectedRows<MemberRow>());

        return valueIds.Count == 0 ? [] : await _objectReader.DescribeAsync(valueIds, cancellationToken);
    }

    /// <summary>
    ///     Reads the complete text of a value.
    /// </summary>
    /// <param name="member">The member with a cut text.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the text, or <see langword="null" /> if the member returned another value.
    /// </returns>
    /// <remarks><see cref="CancelCommands" /> cancels the reading.</remarks>
    public Task<string?> ReadTextAsync(MemberRow member)
    {
        return _objectReader.ReadTextAsync(_objectId, member.Path, ((TextValue)member.Member.Value!).FullLength, _commands.Token);
    }

    /// <summary>
    ///     Selects a member in the list and removes only the filters that hide it.
    /// </summary>
    /// <param name="member">The member.</param>
    public void Find(MemberRow member)
    {
        if (State is StepState.Replaced)
        {
            return;
        }

        if (SearchText.Length > 0 && !member.IsFound(SearchText))
        {
            SearchText = string.Empty;
        }

        if (HasKinds)
        {
            _options.Include(member);
        }

        _groups.Expand(CreateGroups([member]).Single().Name);

        Arrange();
        ShowRow(member);
    }

    /// <summary>
    ///     Moves the focus to the first argument of a member.
    /// </summary>
    /// <param name="member">The member.</param>
    public void RequestArguments(MemberRow member)
    {
        if (State is not StepState.Replaced)
        {
            SelectedRow = member;
            RequestDetails();
            member.Call!.RequestArguments();
        }
    }

    /// <summary>
    ///     Evaluates a member with the arguments of a person.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="isInTransaction"><see langword="true" /> to evaluate the member in a transaction; otherwise, <see langword="false" />.</param>
    /// <returns>A task that represents the asynchronous evaluation.</returns>
    /// <remarks>Revit selects the overload by the arguments. The row of this overload shows the result.</remarks>
    public async Task EvaluateAsync(MemberRow member, bool isInTransaction)
    {
        if (State is StepState.Replaced || member.IsPending)
        {
            return;
        }

        string[] arguments = member.HasArguments ? [..member.Call!.Arguments.Select(argument => argument.Argument)] : [];

        var cancellationToken = _commands.Token;
        Release(member.ShowEvaluation());

        try
        {
            var evaluatedMember = await _objectReader.EvaluateAsync(_objectId, member.Member.Name, arguments, isInTransaction, cancellationToken);
            var overload = evaluatedMember.Key == member.Key ? member : _members.FirstOrDefault(other => other.HasArguments && other.Key == evaluatedMember.Key) ?? member;

            Release(overload.ShowEvaluated(evaluatedMember));
            UpdateSummary();

            if (overload != member)
            {
                member.Skip();
                ShowOverload(member, overload);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            member.Skip();
        }
        catch (Exception exception)
        {
            member.Skip();

            if (exception is RemoteRpcException { DeserializedErrorData: NotFoundError error } && member.HasArguments && member.Call!.TryReject(error.MissingPart))
            {
                RequestDetails();
            }
            else
            {
                Fail(exception);
            }
        }
    }

    /// <summary>
    ///     Offers the open documents in the field of an argument.
    /// </summary>
    /// <param name="argument">The field.</param>
    public void ShowDocuments(ArgumentInput argument)
    {
        argument.ShowDocuments(_session.State.Documents, DocumentId);
    }

    /// <summary>
    ///     Shows the field that changes the value of a member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>The field receives the complete text of the value.</remarks>
    public async Task EditAsync(MemberRow member)
    {
        if (State is StepState.Replaced || !member.CanEdit)
        {
            return;
        }

        SelectedRow = member;
        var cancellationToken = _commands.Token;

        try
        {
            var text = member.HasCutText ? await member.ReadTextAsync(cancellationToken) : member.Member.EditedText;

            if (member.CanEdit)
            {
                member.Show(CreateEditor(member.Member, text, member.Text, (newText, token) => WriteAsync(member, newText, text, token)));
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    /// <summary>
    ///     Writes a new value of a member to the model.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="text">The text of the new value.</param>
    /// <param name="previousText">The text that writes the previous value again, or <see langword="null" /> if the value has no such text.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous writing.</returns>
    /// <remarks>The opening of another object doesn't cancel the writing.</remarks>
    public async Task WriteAsync(MemberRow member, string text, string? previousText, CancellationToken cancellationToken)
    {
        var change = new MemberChange { ObjectId = _objectId, MemberPath = member.Path, Value = member.Member.AddUnit(text, _generalSettings.Current.UnitSystem) };
        var changedMember = (await _objectReader.WriteAsync([change], cancellationToken))[0].Members[0];

        if (_isDisposed)
        {
            Release(changedMember.Value?.ObjectId);
            return;
        }

        Release(member.ShowChange(changedMember, previousText));
        UpdateSummary();
    }

    /// <summary>
    ///     Adds a member to the first group of each object or removes it.
    /// </summary>
    /// <param name="member">The member.</param>
    public void TogglePin(MemberRow member)
    {
        _pinnedMembers.Update(pinnedMembers => pinnedMembers.Toggle(member));
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        base.Dispose();
        _isDisposed = true;
        _summaryUpdates.Stop();
        _commands.Cancel();
        _commands.Dispose();
        _items.Dispose();
        _openObjects.Release(_members.Select(member => member.Member.Value?.ObjectId).OfType<string>());
    }

    /// <inheritdoc />
    /// <remarks>The names appear before Revit reads the object, because only the type of the object is necessary for them.</remarks>
    protected override async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (_parameters is not null)
        {
            ShowMembers(IsLoaded ? await ReadParametersAsync(cancellationToken) : _parameters.Parameters);
            OnPropertyChanged(nameof(CountText));
            return;
        }

        await Task.WhenAll(LoadMembersAsync(cancellationToken), LoadObjectAsync(cancellationToken));

        // Revit finds the extensions of a type and the parameters of an element when it reads the object
        if (!_members.Any(member => member.Key.Kind is MemberKind.Extension) || InspectedObject is { Element: not null } && !_members.Any(member => member.IsParameter))
        {
            ShowMembers(await _objectReader.GetMembersAsync(_objectId, cancellationToken));
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(PropertyChangedEventArgs eventArgs)
    {
        base.OnPropertyChanged(eventArgs);

        if (eventArgs.PropertyName is nameof(Failure))
        {
            UpdateCounts([.._members.Where(_options.Contains)]);
        }
    }

    /// <inheritdoc />
    protected override void ReadVisibleRows()
    {
        _memberReader.SetVisibleRows(VisibleRows.OfType<MemberRow>().ToArray());
        _items.SetVisibleRows(VisibleRows);
    }

    /// <inheritdoc />
    protected override void StopReading()
    {
        _memberReader.Stop();
        _items.Stop();
    }

    /// <inheritdoc />
    protected override void MarkUnread()
    {
        _summaryUpdates.Start();
        _openObjects.Release(_members.Select(member => member.MarkUnread()).OfType<string>().ToArray());
        _items.MarkUnread();
        Arrange();
    }

    // The window shows the numbers of the previous object until Revit returns the names of the members
    private void UpdateCounts(IReadOnlyList<MemberRow> members)
    {
        if (HasKinds && IsVisible && HasContent)
        {
            _options.UpdateCounts(HasList ? members : null);
        }
    }

    private async Task<IReadOnlyList<InspectedMember>> ReadParametersAsync(CancellationToken cancellationToken)
    {
        await _objectReader.DescribeAsync([_objectId], cancellationToken);

        return await _objectReader.GetParametersAsync(_objectId, cancellationToken);
    }

    private async Task LoadMembersAsync(CancellationToken cancellationToken)
    {
        var members = await _objectReader.GetMembersAsync(_objectId, cancellationToken);
        ShowMembers(members);

        if (members.Any(member => member.IsEnumerator))
        {
            await LoadItemsAsync(members.HasVariants, cancellationToken);
            Arrange();
        }

        if (SelectedRow is ItemRow)
        {
            SelectedRow = _items.FindCurrent(SelectedRow);
        }
    }

    private async Task LoadItemsAsync(bool areVariants, CancellationToken cancellationToken)
    {
        try
        {
            await _items.LoadAsync(await _objectReader.GetItemsAsync(_objectId, cancellationToken), areVariants, SearchText.Length == 0 ? FittingRowCount : null, cancellationToken);
        }
        catch (RemoteRpcException exception)
        {
            LogItemsFailed(_logger, exception);
        }
    }

    private async Task LoadObjectAsync(CancellationToken cancellationToken)
    {
        var startTimestamp = _timeProvider.GetTimestamp();
        var inspectedObject = (await _objectReader.DescribeAsync([_objectId], cancellationToken))[0];
        _memberTimes.ResponseTime = _timeProvider.GetElapsedTime(startTimestamp);
        // The active requests have the size for the previous response time
        _memberReader.Resplit();
        InspectedObject = inspectedObject;

        if (Target.Name.Length == 0)
        {
            Target = Target with { Name = InspectorTarget.GetName(inspectedObject) };
        }
    }

    private void Open(ItemRow item, bool isNewWindow)
    {
        SelectedRow = item;
        OpenTarget(new ObjectTarget { ObjectId = item.ObjectId, Name = item.Name, Code = GetSource()?.Code?.CreateItem(item.Index, InspectedObject), Path = item.GetPath(GetSource()?.Path) }, isNewWindow);
    }

    private async Task OpenPathAsync(MemberRow member, bool isNewWindow)
    {
        var cancellationToken = _commands.Token;
        StopReading();

        try
        {
            var owner = _parameters?.Element.Content ?? InspectedObject ?? (await _objectReader.DescribeAsync([_objectId], cancellationToken))[0];
            var value = await _objectReader.OpenAsync($"{owner.Path}.{member.Path}", DocumentId, cancellationToken);

            OpenTarget(new ObjectTarget { ObjectId = value.ObjectId, Name = member.Name, Code = GetCode(member), Path = GetPath(member) }, isNewWindow);
            Release(value.ObjectId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            Fail(exception);
        }

        // The list remains open if the value opened in a new window
        if (State is StepState.Open && Failure is null)
        {
            ReadVisibleRows();
        }
    }

    private void ShowMembers(IReadOnlyList<InspectedMember> members)
    {
        var knownMembers = _members.GroupBy(member => member.Key).ToDictionary(group => group.Key, group => new Queue<MemberRow>(group));

        // The declaration doesn't contain the changes of a descriptor before Revit reads the first object of the type
        _members = members.Select(member => knownMembers.TryGetValue(member.Key, out var rows) && rows.TryPeek(out var row) && row.Declaration.State == member.State ? rows.Dequeue() : new MemberRow(this, member)).ToArray();
        _openObjects.Release(knownMembers.Values.SelectMany(rows => rows).Select(member => member.Member.Value?.ObjectId).OfType<string>().ToArray());

        CompleteLoading();
        Arrange();

        if (SelectedRow is MemberRow selectedRow && !_members.Contains(selectedRow))
        {
            SelectedRow = _members.FirstOrDefault(member => member.Key == selectedRow.Key);
        }

        FindRequestedMember();
    }

    private void ShowOverload(MemberRow member, MemberRow overload)
    {
        overload.Call!.CopyFrom(member.Call!);

        if (SelectedRow == member)
        {
            Find(overload);
        }
    }

    private void FindRequestedMember()
    {
        if (IsVisible && _requestedMember is { } requestedMember && _members.FirstOrDefault(member => member.Key == requestedMember.Key) is { } member)
        {
            _requestedMember = null;
            Find(member);
        }
    }

    private CopiedObject? GetSource()
    {
        return _parameters is not null ? _parameters.Element
            : InspectedObject is { } inspectedObject ? CopiedObject.Create(inspectedObject, _session, DocumentId, Target.Path is not null, Target.Code) : null;
    }

    private MemberCopier? CreateMemberCopier()
    {
        return GetSource() is { } source ? new MemberCopier(source, _members, _objectReader, _session) : null;
    }

    private IReadOnlyList<CopiedObject> CreateCopiedItems()
    {
        var source = GetSource();

        return ItemList.CreateCopiedObjects(GetSelectedRows<ItemRow>(), _session, DocumentId, source?.Path is not null, source?.Code, InspectedObject);
    }

    private CodeExpression? GetCode(MemberRow member)
    {
        return CreateMemberCopier()?.GetCode(member);
    }

    private string? GetPath(MemberRow member)
    {
        return member.Declaration.State is MemberState.Pending ? CreateMemberCopier()?.GetPath(member) : null;
    }

    private IEnumerable<InspectorRow> CreateItemRows()
    {
        var items = HasItemRows ? _items.Find(SearchText) : [];

        return items.Count == 0 ? [] : _groups.Create(ItemsGroupName, items);
    }

    private IEnumerable<InspectorRow> CreateRows(IReadOnlyList<MemberRow> members)
    {
        var foundMembers = SearchText.Length == 0 ? members : members.Where(member => member.IsFound(SearchText)).ToArray();

        return CreateGroups(foundMembers).SelectMany(group => _groups.Create(group.Name, group.Members));
    }

    private void UpdatePins()
    {
        var pinnedMembers = _pinnedMembers.Current.Find(_members).ToHashSet();
        var changedMembers = _members.Where(member => member.IsPinned != pinnedMembers.Contains(member)).ToArray();

        foreach (var member in changedMembers)
        {
            member.IsPinned = !member.IsPinned;
        }

        // The list of an element contains only the pinned parameters
        if (HasKinds && changedMembers.Any(member => member is { IsParameter: true, Member.State: MemberState.Evaluated or MemberState.Failed }))
        {
            UpdateSummary();
        }
    }

    private IEnumerable<(string Name, IReadOnlyList<MemberRow> Members)> CreateGroups(IReadOnlyList<MemberRow> members)
    {
        return new MemberArrangement(_options, SelectedKind, _pinnedMembers.Current).CreateGroups(members);
    }

    private void Release(string? objectId)
    {
        if (objectId is not null)
        {
            _openObjects.Release([objectId]);
        }
    }

    /// <summary>
    ///     Determines whether the queue contains a member in the current state.
    /// </summary>
    /// <remarks>A member with an unknown or a long time delays each later request, therefore the window reads it after the visible rows and the details. A search requires all values at once.</remarks>
    private bool CanRead(MemberRow member)
    {
        if (SearchText.Length > 0)
        {
            return true;
        }

        if (State is not StepState.Preparing)
        {
            return !IsYielding;
        }

        return _isPreparingHiddenRows ? !_memberReader.IsSlow(member) : _memberReader.IsFast(member);
    }

    // The next object replaces the step in the state Replaced, and its last content remains until then
    private void UpdateVisibleSummary()
    {
        if (State is StepState.Open or StepState.Paused && Failure is null)
        {
            UpdateSummary();
        }
    }

    private void UpdateSummary()
    {
        var failures = ListedMembers.Where(member => member.Member.State is MemberState.Failed).ToArray();
        if (!failures.SequenceEqual(Failures))
        {
            Failures = failures;
        }

        var times = ListedMembers.Select(member => member.Member.ComputationMilliseconds).OfType<double>().ToArray();
        Status = times.Length == 0 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"{times.Length:N0} evaluated, {PerformanceText.FormatTime(times.Sum())}");
        OnPropertyChanged(nameof(EvaluatedMembers));
    }

    private void OnMemberReaderRowsRead(object? sender, EventArgs eventArgs)
    {
        if (IsVisible)
        {
            _summaryUpdates.Report(isComplete: !HasUnreadMembers);
        }
        else
        {
            UpdateSummary();
        }

        if (SearchText.Length > 0)
        {
            Arrange();
        }

        CompletePreparation();
    }

    private void OnItemsRowsRead(object? sender, EventArgs eventArgs)
    {
        if (SearchText.Length > 0)
        {
            Arrange();
        }

        CompletePreparation();
    }

    private void OnReaderFailed(object? sender, Exception exception)
    {
        Fail(exception);
    }

    [LoggerMessage(LogLevel.Warning, "Revit returned no items of a collection")]
    private static partial void LogItemsFailed(ILogger logger, Exception exception);
}

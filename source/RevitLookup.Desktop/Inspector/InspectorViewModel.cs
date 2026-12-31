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
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Deletion;
using RevitLookup.Desktop.Documentation;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.CommandLine;
using RevitLookup.Desktop.Settings.General;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Represents the open object with the path that leads to it.
/// </summary>
internal sealed partial class InspectorViewModel : ObservableObject, IDisposable
{
    /// <summary>
    ///     The time in which the window shows the previous content while Revit reads the next one.
    /// </summary>
    /// <remarks>
    ///     The bars in place of the unread values appear after the same time. It also passes between two updates of an incomplete content.
    ///     The applications of JetBrains show a progress after <see href="https://github.com/JetBrains/intellij-community/blob/master/platform/analysis-impl/src/com/intellij/openapi/progress/util/ProgressIndicatorWithDelayedPresentation.java">300 milliseconds</see> (<c>DEFAULT_PROGRESS_DIALOG_POSTPONE_TIME_MILLIS</c>).
    /// </remarks>
    public static readonly TimeSpan ReplacementDelay = TimeSpan.FromMilliseconds(300);

    private readonly CopyOperation _copying = new();
    private readonly ElementDeletion _deletion;
    private readonly SettingsFile<GeneralSettings> _generalSettings;
    private readonly ILogger<InspectorViewModel> _logger;
    private readonly ObjectReader _objectReader;
    private readonly OpenObjects _openObjects;
    private readonly SettingsFile<PinnedMembers> _pinnedMembers;
    private readonly RevitSession _session;
    private readonly MemberTimes _memberTimes;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private readonly TerminalProgram _terminalProgram;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    ///     The time between <see cref="Pause" /> and <see cref="Resume" />, or <see langword="null" />.
    /// </summary>
    private TaskCompletionSource? _pause;

    /// <summary>
    ///     The cancellation of the waiting for the next object, or <see langword="null" />.
    /// </summary>
    private CancellationTokenSource? _replacement;

    /// <summary>
    ///     The start of the waiting for the next object, or <see langword="null" />.
    /// </summary>
    private ReplacementStart? _replacementStart;

    /// <summary>
    ///     The search of the tree for the rows of the open objects, or <see langword="null" />.
    /// </summary>
    private TaskCompletionSource? _rowSearch;

    /// <summary>
    ///     The search text for the members of the next object.
    /// </summary>
    private string _searchText = string.Empty;

    /// <summary>
    ///     The units of the values in the open steps.
    /// </summary>
    private UnitSystem _unitSystem;

    /// <summary>
    ///     Initializes a new instance of the <see cref="InspectorViewModel" /> class.
    /// </summary>
    /// <param name="objectReader">The requests to Revit.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="session">The session with the changes of the model.</param>
    /// <param name="pinnedMembers">The members that are first in the list of each object.</param>
    /// <param name="memberListSettings">The settings with the filter and the order of the members in the next window.</param>
    /// <param name="comparisonSettings">The settings with the layout of the next window.</param>
    /// <param name="generalSettings">The settings with the units and the number of digits.</param>
    /// <param name="memberTimes">The expected times of the members.</param>
    /// <param name="details">The description of the selected member or the open object.</param>
    /// <param name="terminalProgram">The program of the copied commands.</param>
    /// <param name="deletionDialog">The dialog before the deletion of elements.</param>
    /// <param name="timeProvider">The clock that measures the responses.</param>
    /// <param name="logger">The logger of the failures.</param>
    public InspectorViewModel(ObjectReader objectReader, OpenObjects openObjects, RevitSession session, SettingsFile<PinnedMembers> pinnedMembers, SettingsFile<MemberListSettings> memberListSettings, SettingsFile<ComparisonSettings> comparisonSettings, SettingsFile<GeneralSettings> generalSettings, MemberTimes memberTimes, DetailsViewModel details, TerminalProgram terminalProgram, IDeletionDialog deletionDialog, TimeProvider timeProvider, ILogger<InspectorViewModel> logger)
    {
        _objectReader = objectReader;
        _deletion = new ElementDeletion(deletionDialog, objectReader);
        _openObjects = openObjects;
        _session = session;
        _pinnedMembers = pinnedMembers;
        _generalSettings = generalSettings;
        _memberTimes = memberTimes;
        _terminalProgram = terminalProgram;
        _timeProvider = timeProvider;
        _logger = logger;
        Details = details;
        Options = new MemberListOptions(memberListSettings);
        Comparison = new ComparisonOptions(comparisonSettings);
        _unitSystem = generalSettings.Current.UnitSystem;

        session.ModelChanged += OnSessionModelChanged;
        session.UnitsChanged += OnSessionUnitsChanged;
        session.StateChanged += OnSessionStateChanged;
        objectReader.IsWaitingChanged += OnObjectReaderIsWaitingChanged;
        details.Shapes.PropertyChanged += OnShapesPropertyChanged;
        Options.PropertyChanged += OnOptionsPropertyChanged;
        pinnedMembers.Changed += OnPinnedMembersChanged;
        generalSettings.Changed += OnGeneralSettingsChanged;
        Comparison.PropertyChanged += OnComparisonPropertyChanged;
    }

    /// <summary>
    ///     An event that is raised when a person opens a value in a new window.
    /// </summary>
    public event EventHandler<IReadOnlyList<InspectorTarget>>? NewWindowRequested;

    /// <summary>
    ///     An event that is raised when a person selects a branch of the tree in a chart.
    /// </summary>
    public event EventHandler<ObjectGroup>? BranchOpened;

    /// <summary>
    ///     An event that is raised when a person confirmed the deletion of elements.
    /// </summary>
    /// <remarks>The argument is the running deletion. The task fails if Revit rejects it, and the view model shows the reason.</remarks>
    public event EventHandler<Task>? DeletionStarted;

    /// <summary>
    ///     An event that is raised before the window sends the objects of the selected rows to Revit.
    /// </summary>
    public event EventHandler<IReadOnlyList<InspectedObject>>? SelectionSending;

    /// <summary>
    ///     An event that is raised when a person opens a value or returns to a step of the path.
    /// </summary>
    public event EventHandler? Navigated;

    /// <summary>
    ///     An event that is raised when the open object is read again.
    /// </summary>
    public event EventHandler? Refreshed;

    /// <summary>
    ///     Gets the filter and the order of the members.
    /// </summary>
    public MemberListOptions Options { get; }

    /// <summary>
    ///     Gets the layout and the filter of the sets of objects.
    /// </summary>
    public ComparisonOptions Comparison { get; }

    /// <summary>
    ///     Gets the description of the selected member or the open object.
    /// </summary>
    public DetailsViewModel Details { get; }

    /// <summary>
    ///     Gets the path from the first object to the visible one.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentStep), nameof(HasNoObject), nameof(HasPath), nameof(HasMembers), nameof(HasKinds), nameof(HasLayouts), nameof(ListStep), nameof(TableStep), nameof(ChartsStep), nameof(CanHideCommonValues), nameof(IsFilterChanged))]
    public partial IReadOnlyList<InspectorStep> Path { get; private set; } = [];

    /// <summary>
    ///     Gets the path that a person opened last.
    /// </summary>
    /// <remarks>The path replaces <see cref="Path" /> after the first response of Revit, or after <see cref="ReplacementDelay" /> without a response.</remarks>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GoBackCommand))]
    public partial IReadOnlyList<InspectorStep> RequestedPath { get; private set; } = [];

    /// <summary>
    ///     Gets the visible step, or <see langword="null" /> if the window has no object.
    /// </summary>
    public InspectorStep? CurrentStep => Path.Count == 0 ? null : Path[^1];

    /// <summary>
    ///     Gets the identifiers of the objects at the end of <see cref="RequestedPath" />.
    /// </summary>
    /// <remarks>While a collection is open, the property returns the object that contains the collection.</remarks>
    public IReadOnlyList<string> ObjectIds => GetObjectIds(RequestedPath);

    /// <summary>
    ///     Gets the identifiers of the objects on each step of <see cref="RequestedPath" />.
    /// </summary>
    /// <remarks>The property excludes the collections, because they contain other objects.</remarks>
    public IReadOnlyList<IReadOnlyList<string>> ObjectPath => [..RequestedPath.Select(step => step.Target).Where(IsInTree).Select(target => target.ObjectIds)];

    /// <summary>
    ///     Gets a value indicating whether the window shows the previous path in place of <see cref="RequestedPath" />.
    /// </summary>
    public bool IsReplacing => Path != RequestedPath;

    /// <summary>
    ///     Gets or sets a value indicating whether the tree requests the rows of the open objects.
    /// </summary>
    /// <remarks>
    ///     The next object replaces the previous one together with its row, but at most after <see cref="ReplacementDelay" />.
    ///     During the requests of the tree, the next object reads only its visible members, one after another.
    /// </remarks>
    public bool IsFindingRows
    {
        get => _rowSearch is not null;
        set
        {
            if (value)
            {
                _rowSearch ??= new TaskCompletionSource();
                return;
            }

            var rowSearch = _rowSearch;
            _rowSearch = null;

            foreach (var step in Path.Concat(RequestedPath).OfType<MembersStep>())
            {
                step.IsYielding = false;
            }

            rowSearch?.SetResult();
        }
    }

    /// <summary>
    ///     Gets the number of the rows that fit into the list.
    /// </summary>
    /// <value>Defaults to 0 until the view measures the list.</value>
    public int VisibleRowCount { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the visible object is a value of another one.
    /// </summary>
    public bool HasPath => Path.Count > 1;

    /// <summary>
    ///     Gets a value indicating whether the list contains members of an object or parameters.
    /// </summary>
    public bool HasMembers => CurrentStep is null or MembersStep or ComparisonStep;

    /// <summary>
    ///     Gets a value indicating whether a person selects the kind of the members in the list.
    /// </summary>
    public bool HasKinds => CurrentStep is null or MembersStep { HasKinds: true } or ComparisonStep { HasKinds: true };

    /// <summary>
    ///     Gets the content of the list, or <see langword="null" /> if another layout shows the set.
    /// </summary>
    public InspectorStep? ListStep => CurrentStep is ComparisonStep && Comparison.Layout is not ComparisonLayout.List ? null : CurrentStep;

    /// <summary>
    ///     Gets the content of the table, or <see langword="null" /> in another layout.
    /// </summary>
    public ComparisonStep? TableStep => Comparison.Layout is ComparisonLayout.Table ? CurrentStep as ComparisonStep : null;

    /// <summary>
    ///     Gets the content of the charts, or <see langword="null" /> in another layout.
    /// </summary>
    public ComparisonStep? ChartsStep => Comparison.Layout is ComparisonLayout.Charts ? CurrentStep as ComparisonStep : null;

    /// <summary>
    ///     Gets a value indicating whether a person selects the layout of the list.
    /// </summary>
    public bool HasLayouts => CurrentStep is ComparisonStep or ItemsStep;

    /// <summary>
    ///     Gets a value indicating whether a person can remove the members whose value is the same for all objects.
    /// </summary>
    public bool CanHideCommonValues => CurrentStep is ComparisonStep && Comparison.CanHideCommonValues;

    /// <summary>
    ///     Gets a value indicating whether a visible option of the filter differs from its default.
    /// </summary>
    public bool IsFilterChanged => Options.IsOrderChanged
                                   || HasKinds && (Options.HasChangedMembers || !HasLayouts && Options.HasMethodsWithParameters)
                                   || CurrentStep is ComparisonStep && Comparison.IsChanged;

    /// <summary>
    ///     Gets a value indicating whether no object is open and the section requests none.
    /// </summary>
    public bool HasNoObject => CurrentStep is null && _pause is null;

    /// <summary>
    ///     Gets a value indicating whether <see cref="Cancel" /> stops a reading.
    /// </summary>
    public bool CanCancel => RequestedPath is [.., { CanCancel: true }];

    /// <summary>
    ///     Gets the message about the last failed command, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether a request of the list, the details, or the shapes waits for the end of a dialog or a command in Revit.
    /// </summary>
    public bool IsWaiting => _objectReader.IsWaiting || Details.Shapes.IsWaiting;

    /// <summary>
    ///     Opens objects in place of the current ones.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects. A single object opens with its members, and an empty list closes the current objects.</param>
    /// <param name="branchName">The name of the branch with the objects, or <see langword="null" /> if a person selected them one by one.</param>
    /// <param name="groups">The branches that contain the first objects, or <see langword="null" />.</param>
    /// <remarks>
    ///     The next object opens with the search text of the last members.
    ///     If the objects are still visible, their path remains open.
    ///     After <see cref="Pause" />, the previous object is visible until the call of <see cref="Resume" />, but at most during <see cref="ReplacementDelay" />.
    /// </remarks>
    public void Open(IReadOnlyList<string> objectIds, string? branchName = null, IReadOnlyList<ObjectGroup>? groups = null)
    {
        if (IsReplacing && objectIds.SequenceEqual(GetObjectIds(Path)))
        {
            Show(Path);
            return;
        }

        if (Path.LastOrDefault(HasMemberSearch) is { } previousStep)
        {
            _searchText = previousStep.SearchText;
        }

        IReadOnlyList<InspectorStep> path = objectIds switch
        {
            [] => [],
            [var objectId] => [CreateStep(new ObjectTarget { ObjectId = objectId })],
            _ => [CreateStep(new SelectionTarget { SelectedIds = objectIds, Name = branchName is null ? string.Create(CultureInfo.InvariantCulture, $"{objectIds.Count:N0} objects") : string.Create(CultureInfo.InvariantCulture, $"{branchName} ({objectIds.Count:N0})"), Groups = groups ?? [] })]
        };

        if (path is [var nextStep] && HasMemberSearch(nextStep))
        {
            nextStep.SearchText = _searchText;
        }

        Show(path, _pause?.Task ?? Task.CompletedTask);
    }

    /// <summary>
    ///     Opens an object with the path that leads to it.
    /// </summary>
    /// <param name="path">The path from the first object to the open one.</param>
    public void OpenPath(IReadOnlyList<InspectorTarget> path)
    {
        Navigate(path.Select(CreateStep).ToArray());
    }

    /// <summary>
    ///     Opens the objects on a path that a person entered and selects its last member or its variant with an exception.
    /// </summary>
    /// <param name="path">The objects that Revit returned.</param>
    public void Open(OpenedPath path)
    {
        OpenPath(path.Targets);

        switch (RequestedPath)
        {
            case [.., MembersStep step] when path.Member is { } member:
                step.Find(member);
                break;
            case [.., ItemsStep step] when path.FailedVariant is { } variant:
                step.Find(variant);
                break;
            case [.., ComparisonStep step] when path.FailedVariant is { } variant:
                step.Find(variant);
                break;
        }
    }

    /// <summary>
    ///     Adds the object that contains the open one to the start of the path.
    /// </summary>
    /// <param name="owner">The element or the document.</param>
    /// <remarks>The method ignores the owner if a person opened the object from another one.</remarks>
    public void ShowOwner(InspectedObject owner)
    {
        if (RequestedPath is not [var step])
        {
            return;
        }

        var isVisible = !IsReplacing;
        RequestedPath = [CreateStep(new ObjectTarget { ObjectId = owner.ObjectId, Name = InspectorTarget.GetName(owner) }), step];

        if (isVisible)
        {
            Path = RequestedPath;
        }
    }

    /// <summary>
    ///     Creates the text of the selected rows for the clipboard.
    /// </summary>
    /// <param name="format">The format, or <see langword="null" /> for the one of the key Ctrl+C.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the text, or <see langword="null" /> if a person canceled the operation or a request failed.
    /// </returns>
    public async Task<string?> CreateCopyTextAsync(CopyFormat? format)
    {
        string? text = null;

        if (CurrentStep is { State: not StepState.Replaced } step)
        {
            await RunAsync(async () => text = await _copying.RunAsync(token => step.CreateCopyTextAsync(format ?? step.GetCopyOptions([]).MainFormat, token)));
        }

        return format is CopyFormat.Command && text is { Length: > 0 } ? _terminalProgram.CompleteCommand(text) : text;
    }

    /// <summary>
    ///     Reads the descriptions of the objects in the selected rows for the menu.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the objects, or an empty list if the rows contain only plain values or the request failed.
    /// </returns>
    public async Task<IReadOnlyList<InspectedObject>> DescribeSelectionAsync()
    {
        try
        {
            return CurrentStep is { } step ? await step.DescribeSelectionAsync(includesUnread: false, CancellationToken.None) : [];
        }
        catch (Exception exception) when (exception is RemoteRpcException or ConnectionLostException or ObjectDisposedException)
        {
            LogRequestFailed(_logger, exception);

            return [];
        }
    }

    /// <summary>
    ///     Finds the page of the selected member. Without a selected member, finds the page of the selected or the open object.
    /// </summary>
    /// <returns>The address, or <see langword="null" /> if the documentation has no page.</returns>
    public Uri? FindDocumentation()
    {
        return RequestedPath.LastOrDefault() switch
        {
            { SelectedRow: DeclaredRow row } => DocumentationPage.Find(row.Declaration, _session.RevitVersion),
            { SelectedRow: ItemRow row } => row.Item is { } item ? DocumentationPage.Find(item.Type, _session.RevitVersion) : null,
            MembersStep { InspectedObject: { } inspectedObject } => DocumentationPage.Find(inspectedObject.Type, _session.RevitVersion),
            ComparisonStep { Overview.Type: { } type } => DocumentationPage.Find(type, _session.RevitVersion),
            _ => null
        };
    }

    /// <summary>
    ///     Returns to a step of the path.
    /// </summary>
    /// <param name="step">The step.</param>
    /// <remarks>The method ignores a visible step that another path replaces.</remarks>
    public void GoTo(InspectorStep step)
    {
        if (!RequestedPath.Contains(step))
        {
            return;
        }

        Navigate(RequestedPath.TakeWhile(other => other != step).Append(step).ToArray());
    }

    /// <summary>
    ///     Reads the open object again.
    /// </summary>
    /// <remarks>
    ///     The method does nothing while Revit reads the next object for the first time.
    ///     If the add-in doesn't know the object, the method opens it by its path.
    /// </remarks>
    [RelayCommand]
    public void Refresh()
    {
        if (IsReplacing)
        {
            return;
        }

        if (CurrentStep is { ContentPath: { } path } step && step.Failure == InspectorFailure.ObjectUnknown)
        {
            _ = OpenAgainAsync(step, path);
        }
        else
        {
            CurrentStep?.Refresh();
        }

        Refreshed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Cancels the reading of the open object until the next call of <see cref="Resume" />.
    /// </summary>
    public void Pause()
    {
        _pause ??= new TaskCompletionSource();
        OnPropertyChanged(nameof(HasNoObject));

        if (CurrentStep is { State: StepState.Open } step)
        {
            step.Stop(StepState.Paused);
        }
    }

    /// <summary>
    ///     Continues the reading of the open object after <see cref="Pause" />.
    /// </summary>
    public void Resume()
    {
        var pause = _pause;
        _pause = null;
        OnPropertyChanged(nameof(HasNoObject));

        if (CurrentStep is { State: StepState.Paused } step)
        {
            step.Start();
        }

        pause?.SetResult();
    }

    /// <summary>
    ///     Attempts to cancel the copying.
    /// </summary>
    /// <returns><see langword="true" /> if a copying was active; otherwise, <see langword="false" />.</returns>
    public bool TryCancelCopying()
    {
        return _copying.TryCancel();
    }

    /// <summary>
    ///     Cancels the reading of the open object.
    /// </summary>
    [RelayCommand]
    public void Cancel()
    {
        RequestedPath.LastOrDefault()?.Cancel();
    }

    /// <summary>
    ///     Opens the same path as another window.
    /// </summary>
    /// <param name="source">The content of the window.</param>
    /// <param name="path">The path from the first object to the open one.</param>
    public void CopyFrom(InspectorViewModel source, IReadOnlyList<InspectorTarget> path)
    {
        Options.CopyFrom(source.Options);
        Comparison.CopyFrom(source.Comparison);
        Show(path.Select(CreateStep).ToArray());
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _session.ModelChanged -= OnSessionModelChanged;
        _session.UnitsChanged -= OnSessionUnitsChanged;
        _session.StateChanged -= OnSessionStateChanged;
        _objectReader.IsWaitingChanged -= OnObjectReaderIsWaitingChanged;
        Details.Shapes.PropertyChanged -= OnShapesPropertyChanged;
        Options.PropertyChanged -= OnOptionsPropertyChanged;
        _pinnedMembers.Changed -= OnPinnedMembersChanged;
        _copying.TryCancel();
        _generalSettings.Changed -= OnGeneralSettingsChanged;
        CancelReplacement();
        Details.Dispose();

        foreach (var step in Path.Union(RequestedPath))
        {
            step.Dispose();
        }
    }

    [RelayCommand(CanExecute = nameof(HasPreviousStep))]
    private void GoBack()
    {
        GoTo(RequestedPath[^2]);
    }

    private bool HasPreviousStep()
    {
        return RequestedPath.Count > 1;
    }

    [RelayCommand]
    private void ShowAll()
    {
        CurrentStep?.ShowAll();
    }

    [RelayCommand]
    private void ResetFilter()
    {
        Options.ResetCommand.Execute(null);
        Comparison.Reset();
    }

    [RelayCommand]
    private void ReadAll()
    {
        (CurrentStep as ComparisonStep)?.ReadAll();
    }

    [RelayCommand]
    private void CloseError()
    {
        ErrorMessage = null;
    }

    /// <summary>
    ///     Runs a command of an object in the selected rows and opens the objects that it returned.
    /// </summary>
    [RelayCommand]
    private Task RunActionAsync(ObjectCommand command)
    {
        return RunAsync(async () =>
        {
            var step = CurrentStep;
            var objectIds = await _objectReader.RunActionAsync(command.ObjectId, command.Action.Id, CancellationToken.None);

            step?.OpenResult(command.Action, objectIds);
        }, exception => exception.GetPartMessage(command.Action.Name));
    }

    /// <summary>
    ///     Shows the field that changes a value.
    /// </summary>
    [RelayCommand]
    private Task EditValueAsync(DeclaredRow member)
    {
        return RunAsync(member.EditAsync);
    }

    /// <summary>
    ///     Writes the value that a member had before the first change in the window.
    /// </summary>
    [RelayCommand]
    private Task RestoreValueAsync(DeclaredRow member)
    {
        return RunAsync(member.RestoreAsync, exception => exception.GetPartMessage(member.Name));
    }

    [RelayCommand]
    private Task SelectInRevitAsync()
    {
        return SendSelectionAsync(_objectReader.SelectAsync);
    }

    [RelayCommand]
    private Task ShowInRevitAsync()
    {
        return SendSelectionAsync(_objectReader.ShowAsync);
    }

    /// <summary>
    ///     Deletes the elements in the selected rows after a confirmation.
    /// </summary>
    [RelayCommand]
    private Task DeleteAsync()
    {
        return RunAsync(async () =>
        {
            if (await _deletion.StartAsync(await DescribeRowsAsync(), CancellationToken.None) is { } deletion)
            {
                DeletionStarted?.Invoke(this, deletion);
                await deletion;
            }
        });
    }

    /// <summary>
    ///     Sends the elements and the geometry in the selected rows to Revit.
    /// </summary>
    private Task SendSelectionAsync(Func<IReadOnlyList<string>, CancellationToken, Task> send)
    {
        return RunAsync(async () =>
        {
            InspectedObject[] objects = [..(await DescribeRowsAsync()).Where(static inspectedObject => inspectedObject.IsSelectable)];

            if (objects.Length > 0)
            {
                SelectionSending?.Invoke(this, objects);
                await send(Array.ConvertAll(objects, static inspectedObject => inspectedObject.ObjectId), CancellationToken.None);
            }
        }, static exception => exception.SelectionMessage);
    }

    private async Task<IReadOnlyList<InspectedObject>> DescribeRowsAsync()
    {
        return RequestedPath is [.., var step] ? await step.DescribeSelectionAsync(includesUnread: true, CancellationToken.None) : [];
    }

    private async Task RunAsync(Func<Task> operation, Func<RemoteRpcException, string>? describeFailure = null)
    {
        ErrorMessage = null;

        try
        {
            await operation();
        }
        catch (Exception exception) when (exception is ConnectionLostException or ObjectDisposedException)
        {
        }
        catch (RemoteRpcException exception)
        {
            LogRequestFailed(_logger, exception);
            ErrorMessage = describeFailure?.Invoke(exception) ?? exception.UserMessage;
        }
    }

    private async Task OpenAgainAsync(InspectorStep step, string path)
    {
        try
        {
            var openedObject = await _objectReader.OpenAsync(path, step.DocumentId, CancellationToken.None);

            if (CurrentStep == step && !IsReplacing)
            {
                var nextStep = CreateStep(step.Target.WithObject(openedObject.ObjectId));
                nextStep.SearchText = step.SearchText;
                Navigate([..Path.SkipLast(1), nextStep]);
            }

            _openObjects.Release([openedObject.ObjectId]);
        }
        catch (Exception exception)
        {
            LogRequestFailed(_logger, exception);
            step.Fail(exception);
        }
    }

    private static IReadOnlyList<string> GetObjectIds(IReadOnlyList<InspectorStep> path)
    {
        return path.Select(step => step.Target).LastOrDefault(IsInTree)?.ObjectIds ?? [];
    }

    private static bool IsInTree(InspectorTarget target)
    {
        return target is not (CollectionTarget or ParametersTarget or ValuesTarget or SelectionTarget { IsFiltered: true });
    }

    private bool HasMemberSearch(InspectorStep step)
    {
        return step is MembersStep { HasKinds: true } || step is ComparisonStep { HasKinds: true } && Comparison.Layout is not ComparisonLayout.Table;
    }

    private InspectorStep CreateStep(InspectorTarget target)
    {
        InspectorStep step = target switch
        {
            MembersTarget item => new MembersStep(item, _objectReader, _openObjects, Options, _pinnedMembers, _generalSettings, _memberTimes, _session, _timeProvider, _logger),
            ItemsTarget { HasObjectList: true } objects when Comparison.Layout is ComparisonLayout.List => CreateItemsStep(objects),
            ItemsTarget set => CreateComparisonStep(set)
        };
        step.ChangeRejected += OnStepChangeRejected;

        return step;
    }

    private ItemsStep CreateItemsStep(ItemsTarget target)
    {
        var step = new ItemsStep(target, _objectReader, _openObjects, _session, _timeProvider);
        step.ParametersFound += OnItemsStepParametersFound;

        return step;
    }

    private ComparisonStep CreateComparisonStep(ItemsTarget target)
    {
        var step = new ComparisonStep(target, _objectReader, _openObjects, Comparison, Options, _pinnedMembers, _generalSettings, _session, _timeProvider);
        step.ParametersFound += OnItemsStepParametersFound;
        step.BranchOpened += OnComparisonStepBranchOpened;

        return step;
    }

    private void Show(IReadOnlyList<InspectorStep> path)
    {
        Show(path, Task.CompletedTask);
    }

    /// <summary>
    ///     Opens a path that a person selected in the window.
    /// </summary>
    private void Navigate(IReadOnlyList<InspectorStep> path)
    {
        Show([..path.SkipLast(1), ApplyLayout(path[^1])], Task.CompletedTask, isNavigation: true);
    }

    private InspectorStep ApplyLayout(InspectorStep step)
    {
        return step is ItemsStep && Comparison.Layout is not ComparisonLayout.List || step is ComparisonStep { Target: ItemsTarget { HasObjectList: true } } && Comparison.Layout is ComparisonLayout.List ? CreateStep(step.Target) : step;
    }

    /// <summary>
    ///     Opens a path. The visible step remains until the last step of the path has its first content and the pause is over.
    /// </summary>
    private void Show(IReadOnlyList<InspectorStep> path, Task pause, bool isNavigation = false, ReplacementStart? start = null)
    {
        CancelReplacement();

        foreach (var unusedStep in RequestedPath.Except(Path).Except(path))
        {
            unusedStep.Dispose();
        }

        foreach (var previousStep in Path.Except(path))
        {
            previousStep.CancelCommands();
        }

        RequestedPath = path;

        if (isNavigation)
        {
            Navigated?.Invoke(this, EventArgs.Empty);
        }

        if (CurrentStep is { HasContent: true } step && path is [.., var nextStep] && nextStep != step && (!nextStep.HasContent || nextStep.HasOutdatedQuantities))
        {
            step.Stop(StepState.Replaced);
            _ = ReplaceAsync(step, nextStep, pause, start ?? new ReplacementStart(_timeProvider.GetTimestamp(), step.SearchText));
        }
        else
        {
            ShowRequestedPath(CurrentStep is { HasContent: false, IsDelayed: true });
        }
    }

    private async Task ReplaceAsync(InspectorStep previousStep, InspectorStep nextStep, Task pause, ReplacementStart start)
    {
        (nextStep as MembersStep)?.IsYielding = IsFindingRows;

        using var replacement = new CancellationTokenSource();
        var remainingDelay = ReplacementDelay - _timeProvider.GetElapsedTime(start.Timestamp);
        using var delay = new CancellationTokenSource(remainingDelay > TimeSpan.Zero ? remainingDelay : TimeSpan.Zero, _timeProvider);
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(replacement.Token, delay.Token);
        _replacement = replacement;
        _replacementStart = start;

        try
        {
            await nextStep.PrepareAsync(VisibleRowCount, waiting.Token);
            await Task.WhenAll(Details.PrepareAsync(nextStep, replacement.Token), PrepareHiddenRowsAsync(waiting.Token)).WaitAsync(waiting.Token);
        }
        catch (OperationCanceledException) when (waiting.IsCancellationRequested)
        {
        }

        if (_replacement != replacement)
        {
            return;
        }

        _replacement = null;
        _replacementStart = null;

        if (previousStep.SearchText != start.SearchText)
        {
            nextStep.SearchText = previousStep.SearchText;
        }

        ShowRequestedPath(delay.IsCancellationRequested);

        async Task PrepareHiddenRowsAsync(CancellationToken cancellationToken)
        {
            await pause.WaitAsync(cancellationToken);

            while (_rowSearch is { } rowSearch)
            {
                await rowSearch.Task.WaitAsync(cancellationToken);
            }

            await nextStep.PrepareHiddenRowsAsync(cancellationToken);
        }
    }

    private void CancelReplacement()
    {
        var replacement = _replacement;
        _replacement = null;
        _replacementStart = null;
        replacement?.Cancel();
    }

    private void ShowRequestedPath(bool isDelayed)
    {
        var previousPath = Path;
        if (CurrentStep is { } previousStep)
        {
            previousStep.Stop(StepState.Closed);
            previousStep.TargetOpened -= OnCurrentStepTargetOpened;
        }

        if (RequestedPath is [.., var nextStep])
        {
            nextStep.IsDelayed = isDelayed;
        }

        Path = RequestedPath;
        if (CurrentStep is { } step)
        {
            step.TargetOpened += OnCurrentStepTargetOpened;
            (step as MembersStep)?.IsYielding = IsFindingRows;
            step.Start();
        }

        Details.Show(CurrentStep);

        foreach (var removedStep in previousPath.Except(Path))
        {
            removedStep.Dispose();
        }
    }

    private void OnCurrentStepTargetOpened(object? sender, TargetOpenedEventArgs eventArgs)
    {
        if (eventArgs.IsNewWindow)
        {
            NewWindowRequested?.Invoke(this, [.. Path.Select(step => step.Target), .. eventArgs.Targets]);
        }
        else
        {
            Navigate([.. RequestedPath, .. eventArgs.Targets.Select(CreateStep)]);
        }
    }

    private void OnStepChangeRejected(object? sender, string? reason)
    {
        ErrorMessage = reason;
    }

    private void OnItemsStepParametersFound(object? sender, ParametersTarget target)
    {
        var parameters = CreateStep(target);
        parameters.SearchText = ((InspectorStep)sender!).SearchText;

        Show(RequestedPath.Select(step => step == sender ? parameters : step).ToArray(), Task.CompletedTask, start: _replacementStart);
    }

    private void OnComparisonStepBranchOpened(object? sender, ObjectGroup group)
    {
        BranchOpened?.Invoke(this, group);
    }

    partial void OnPathChanged(IReadOnlyList<InspectorStep> value)
    {
        UpdateDetailsWidth();
    }

    private void UpdateDetailsWidth()
    {
        Details.HasWideContent = TableStep is not null || ChartsStep is not null;
    }

    private void OnSessionModelChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => MarkOutdated(), null);
    }

    private void MarkOutdated()
    {
        foreach (var step in Path.Union(RequestedPath))
        {
            step.MarkOutdated();
        }
    }

    private void OnSessionStateChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => Details.Call?.UpdateDocuments(), null);
    }

    private void OnSessionUnitsChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ =>
        {
            if (_unitSystem is UnitSystem.Project)
            {
                ReadQuantities();
            }
        }, null);
    }

    private void ReadQuantities()
    {
        foreach (var step in Path.Union(RequestedPath))
        {
            step.ReadQuantities();
        }

        Details.UpdateUnits();
    }

    private void OnObjectReaderIsWaitingChanged(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(nameof(IsWaiting));
    }

    private void OnShapesPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(DrawnShapes.IsWaiting))
        {
            OnPropertyChanged(nameof(IsWaiting));
        }
    }

    private void OnOptionsPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(MemberListOptions.IsChanged))
        {
            OnPropertyChanged(nameof(IsFilterChanged));
        }
        else
        {
            CurrentStep?.Arrange();
        }
    }

    private void OnPinnedMembersChanged(object? sender, EventArgs eventArgs)
    {
        CurrentStep?.Arrange();
    }

    private void OnGeneralSettingsChanged(object? sender, EventArgs eventArgs)
    {
        foreach (var step in Path.Union(RequestedPath))
        {
            step.UpdateNumbers();
        }

        if (_generalSettings.Current.UnitSystem != _unitSystem)
        {
            _unitSystem = _generalSettings.Current.UnitSystem;
            ReadQuantities();
        }
    }

    private void OnComparisonPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(ComparisonOptions.Layout):
                OnPropertyChanged(nameof(ListStep));
                OnPropertyChanged(nameof(TableStep));
                OnPropertyChanged(nameof(ChartsStep));
                UpdateDetailsWidth();
                ChangeLayout();
                break;
            case nameof(ComparisonOptions.HasCommonValues) or nameof(ComparisonOptions.Columns):
                CurrentStep?.Arrange();
                break;
            case nameof(ComparisonOptions.CanHideCommonValues):
                OnPropertyChanged(nameof(CanHideCommonValues));
                break;
            case nameof(ComparisonOptions.IsChanged):
                OnPropertyChanged(nameof(IsFilterChanged));
                break;
        }
    }

    private void ChangeLayout()
    {
        if (RequestedPath is not [.., var step])
        {
            return;
        }

        if (ApplyLayout(step) is var nextStep && nextStep != step)
        {
            Show([..RequestedPath.SkipLast(1), nextStep]);
        }
        else
        {
            (step as ComparisonStep)?.ChangeLayout();
        }
    }

    [LoggerMessage(LogLevel.Warning, "A command of the list failed")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);

    /// <summary>
    ///     Represents the moment when a person opened another path and the search text at this moment.
    /// </summary>
    private readonly record struct ReplacementStart(long Timestamp, string SearchText);
}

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
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Documentation;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Settings.General;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Inspector;

/// <summary>
///     Represents the open object with the path that leads to it.
/// </summary>
internal sealed partial class InspectorViewModel : ObservableObject, IDisposable
{
    private readonly CopyOperation _copying = new();
    private readonly SettingsFile<GeneralSettings> _generalSettings;
    private readonly ILogger<InspectorViewModel> _logger;
    private readonly ObjectReader _objectReader;
    private readonly OpenObjects _openObjects;
    private readonly SettingsFile<PinnedMembers> _pinnedMembers;
    private readonly RevitSession _session;
    private readonly SlowMembers _slowMembers;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private readonly TimeProvider _timeProvider;

    /// <summary>
    ///     The search text for the members of the next object.
    /// </summary>
    private string _searchText = string.Empty;

    /// <summary>
    ///     Initializes a new instance of the <see cref="InspectorViewModel" /> class.
    /// </summary>
    /// <param name="objectReader">The requests to Revit.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="session">The session with the changes of the model.</param>
    /// <param name="pinnedMembers">The members that are first in the list of each object.</param>
    /// <param name="generalSettings">The settings with the number of digits.</param>
    /// <param name="slowMembers">The members that are read after all others.</param>
    /// <param name="details">The description of the selected member or the open object.</param>
    /// <param name="timeProvider">The clock that measures the responses.</param>
    /// <param name="logger">The logger of the failures.</param>
    public InspectorViewModel(ObjectReader objectReader, OpenObjects openObjects, RevitSession session, SettingsFile<PinnedMembers> pinnedMembers, SettingsFile<GeneralSettings> generalSettings, SlowMembers slowMembers, DetailsViewModel details, TimeProvider timeProvider, ILogger<InspectorViewModel> logger)
    {
        _objectReader = objectReader;
        _openObjects = openObjects;
        _session = session;
        _pinnedMembers = pinnedMembers;
        _generalSettings = generalSettings;
        _slowMembers = slowMembers;
        _timeProvider = timeProvider;
        _logger = logger;
        Details = details;

        session.ModelChanged += OnSessionModelChanged;
        objectReader.IsWaitingChanged += OnObjectReaderIsWaitingChanged;
        Options.PropertyChanged += OnOptionsPropertyChanged;
        pinnedMembers.Changed += OnPinnedMembersChanged;
        generalSettings.Changed += OnGeneralSettingsChanged;
    }

    /// <summary>
    ///     An event that is raised when a person opens a value in a new window.
    /// </summary>
    public event EventHandler<IReadOnlyList<InspectorTarget>>? NewWindowRequested;

    /// <summary>
    ///     An event that is raised when a person opens a value or returns to a step of the path.
    /// </summary>
    public event EventHandler? Navigated;

    /// <summary>
    ///     Gets the filter and the order of the members.
    /// </summary>
    public MemberListOptions Options { get; } = new();

    /// <summary>
    ///     Gets the description of the selected member or the open object.
    /// </summary>
    public DetailsViewModel Details { get; }

    /// <summary>
    ///     Gets the path from the first object to the open one.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentStep), nameof(HasPath), nameof(HasMembers), nameof(HasMemberIcons))]
    [NotifyCanExecuteChangedFor(nameof(GoBackCommand))]
    public partial IReadOnlyList<InspectorStep> Path { get; private set; } = [];

    /// <summary>
    ///     Gets the open step, or <see langword="null" /> if the window has no object.
    /// </summary>
    public InspectorStep? CurrentStep => Path.Count == 0 ? null : Path[^1];

    /// <summary>
    ///     Gets the identifiers of the open objects.
    /// </summary>
    /// <remarks>While a collection is open, the property returns the object that contains the collection.</remarks>
    public IReadOnlyList<string> ObjectIds => Path.Select(step => step.Target).LastOrDefault(target => target is not CollectionTarget)?.ObjectIds ?? [];

    /// <summary>
    ///     Gets a value indicating whether the open object is a value of another one.
    /// </summary>
    public bool HasPath => Path.Count > 1;

    /// <summary>
    ///     Gets a value indicating whether the list contains members of an object.
    /// </summary>
    public bool HasMembers => CurrentStep is null or MembersStep;

    /// <summary>
    ///     Gets a value indicating whether the rows show the kinds of the members.
    /// </summary>
    /// <remarks>The members of one kind have no icons, because the list of the kinds shows this kind.</remarks>
    public bool HasMemberIcons => HasMembers && Options.SelectedKind.Kind is null;

    /// <summary>
    ///     Gets a value indicating whether <see cref="Cancel" /> stops a reading.
    /// </summary>
    public bool CanCancel => CurrentStep is { CanCancel: true };

    /// <summary>
    ///     Gets the message about the last failed command, or <see langword="null" />.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether Revit waits for the end of a dialog or a command.
    /// </summary>
    public bool IsWaiting => _objectReader.IsWaiting;

    /// <summary>
    ///     Opens objects in place of the current ones.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects. A single object opens with its members, and an empty list closes the current objects.</param>
    /// <remarks>The next object opens with the search text of the last members.</remarks>
    public void Open(IReadOnlyList<string> objectIds)
    {
        if (Path.OfType<MembersStep>().LastOrDefault() is { } membersStep)
        {
            _searchText = membersStep.SearchText;
        }

        Show(objectIds switch
        {
            [] => [],
            [var objectId] => [CreateStep(new ObjectTarget { ObjectId = objectId })],
            _ => [CreateStep(new SelectionTarget { SelectedIds = objectIds, Name = string.Create(CultureInfo.InvariantCulture, $"{objectIds.Count:N0} objects") })]
        });

        if (CurrentStep is MembersStep)
        {
            CurrentStep.SearchText = _searchText;
        }
    }

    /// <summary>
    ///     Opens an object with the path that leads to it.
    /// </summary>
    /// <param name="path">The path from the first object to the open one.</param>
    public void OpenPath(IReadOnlyList<InspectorTarget> path)
    {
        Show(path.Select(CreateStep).ToArray());
        Navigated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Opens the objects on a path that a person entered and selects its last member.
    /// </summary>
    /// <param name="path">The objects that Revit returned.</param>
    public void Open(OpenedPath path)
    {
        OpenPath(path.Targets);

        if (path.Member is { } member && CurrentStep is MembersStep step)
        {
            step.Find(member);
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

        if (CurrentStep is { } step)
        {
            await RunAsync(async () => text = await _copying.RunAsync(token => step.CreateCopyTextAsync(format ?? step.GetCopyOptions([]).MainFormat, token)));
        }

        return text;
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
        return CurrentStep switch
        {
            { SelectedRow: MemberRow row } => DocumentationPage.Find(row.Declaration, _session.RevitVersion),
            { SelectedRow: ItemRow row } => row.Item is { } item ? DocumentationPage.Find(item.Type, _session.RevitVersion) : null,
            MembersStep { InspectedObject: { } inspectedObject } => DocumentationPage.Find(inspectedObject.Type, _session.RevitVersion),
            _ => null
        };
    }

    /// <summary>
    ///     Returns to a step of the path.
    /// </summary>
    /// <param name="step">The step.</param>
    public void GoTo(InspectorStep step)
    {
        Show(Path.TakeWhile(other => other != step).Append(step).ToArray());
        Navigated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Reads the open object again.
    /// </summary>
    [RelayCommand]
    public void Refresh()
    {
        CurrentStep?.Refresh();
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
    public void Cancel()
    {
        CurrentStep?.Cancel();
    }

    /// <summary>
    ///     Opens the same path as another window.
    /// </summary>
    /// <param name="source">The content of the window.</param>
    /// <param name="path">The path from the first object to the open one.</param>
    public void CopyFrom(InspectorViewModel source, IReadOnlyList<InspectorTarget> path)
    {
        Options.CopyFrom(source.Options);
        Show(path.Select(CreateStep).ToArray());
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _session.ModelChanged -= OnSessionModelChanged;
        _objectReader.IsWaitingChanged -= OnObjectReaderIsWaitingChanged;
        Options.PropertyChanged -= OnOptionsPropertyChanged;
        _pinnedMembers.Changed -= OnPinnedMembersChanged;
        _copying.TryCancel();
        _generalSettings.Changed -= OnGeneralSettingsChanged;
        Details.Dispose();

        foreach (var step in Path)
        {
            step.Dispose();
        }
    }

    [RelayCommand(CanExecute = nameof(HasPath))]
    private void GoBack()
    {
        GoTo(Path[^2]);
    }

    [RelayCommand]
    private void ShowAll()
    {
        CurrentStep?.ShowAll();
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
        });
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
    ///     Sends the elements and the geometry in the selected rows to Revit. If Revit can't select a value of the rows, the command acts on the open objects.
    /// </summary>
    private Task SendSelectionAsync(Func<IReadOnlyList<string>, CancellationToken, Task> send)
    {
        return RunAsync(async () =>
        {
            var objectIds = CurrentStep is { } step ? GetSelectableIds(await step.DescribeSelectionAsync(includesUnread: true, CancellationToken.None)) : [];
            if (objectIds.Count == 0 && ObjectIds.Count > 0)
            {
                objectIds = GetSelectableIds(await _objectReader.DescribeAsync(ObjectIds, CancellationToken.None));
            }

            if (objectIds.Count > 0)
            {
                await send(objectIds, CancellationToken.None);
            }
        });
    }

    private async Task RunAsync(Func<Task> operation)
    {
        ErrorMessage = null;

        try
        {
            await operation();
        }
        catch (Exception exception) when (exception is ConnectionLostException or ObjectDisposedException)
        {
            // The window closes together with the connection
        }
        catch (RemoteRpcException exception)
        {
            LogRequestFailed(_logger, exception);
            ErrorMessage = exception.UserMessage;
        }
    }

    private static IReadOnlyList<string> GetSelectableIds(IEnumerable<InspectedObject> objects)
    {
        return [..objects.Where(static inspectedObject => inspectedObject.IsSelectable).Select(inspectedObject => inspectedObject.ObjectId)];
    }

    private InspectorStep CreateStep(InspectorTarget target)
    {
        return target switch
        {
            ObjectTarget item => new MembersStep(item, _objectReader, _openObjects, Options, _pinnedMembers, _generalSettings, _slowMembers, _session, _timeProvider, _logger),
            ItemsTarget items => new ItemsStep(items, _objectReader, _openObjects, _session, _timeProvider)
        };
    }

    private void Show(IReadOnlyList<InspectorStep> path)
    {
        var previousPath = Path;
        if (CurrentStep is { } previousStep)
        {
            previousStep.Stop();
            previousStep.TargetOpened -= OnCurrentStepTargetOpened;
        }

        Path = path;
        if (CurrentStep is { } step)
        {
            step.TargetOpened += OnCurrentStepTargetOpened;
            step.Start();
        }

        Details.Show(CurrentStep);

        foreach (var removedStep in previousPath.Except(path))
        {
            removedStep.Dispose();
        }
    }

    private void OnCurrentStepTargetOpened(object? sender, TargetOpenedEventArgs eventArgs)
    {
        if (eventArgs.IsNewWindow)
        {
            NewWindowRequested?.Invoke(this, [.. Path.Select(step => step.Target), eventArgs.Target]);
        }
        else
        {
            Show([.. Path, CreateStep(eventArgs.Target)]);
            Navigated?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnSessionModelChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => MarkOutdated(), null);
    }

    private void MarkOutdated()
    {
        foreach (var step in Path)
        {
            step.MarkOutdated();
        }
    }

    private void OnObjectReaderIsWaitingChanged(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(nameof(IsWaiting));
    }

    private void OnOptionsPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is not nameof(MemberListOptions.IsChanged))
        {
            OnPropertyChanged(nameof(HasMemberIcons));
            CurrentStep?.Arrange();
        }
    }

    private void OnPinnedMembersChanged(object? sender, EventArgs eventArgs)
    {
        CurrentStep?.Arrange();
    }

    private void OnGeneralSettingsChanged(object? sender, EventArgs eventArgs)
    {
        (CurrentStep as MembersStep)?.UpdateNumbers();
    }

    [LoggerMessage(LogLevel.Warning, "A command of the list failed")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);
}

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

using System.Threading.Channels;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Events;
using RevitLookup.Desktop.BottomPanel.Events.Arguments;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using StreamJsonRpc;

namespace RevitLookup.Desktop.BottomPanel.Events;

/// <summary>
///     Represents the events that Revit raised during the recording.
/// </summary>
/// <remarks>
///     <para>All windows show the same events, because Revit has one subscription for each connection.</para>
///     <para>The user interface thread calls the methods and receives the events.</para>
/// </remarks>
[ObservableObject]
internal sealed partial class EventRecorder : BackgroundService
{
    /// <summary>
    ///     The largest number of the rows.
    /// </summary>
    public const int MaxRowCount = 10_000;

    private const string DocumentChangedEvent = "Autodesk.Revit.ApplicationServices.Application.DocumentChanged";

    private static readonly TimeSpan UpdateInterval = TimeSpan.FromMilliseconds(100);

    private readonly Dictionary<string, EventArgumentsMembers> _arguments = [];
    private readonly IEvents _events;
    private readonly ILogger<EventRecorder> _logger;
    private readonly ObjectReader _objectReader;
    private readonly OpenObjects _openObjects;
    private readonly Channel<RecordedEvent> _receivedEvents = Channel.CreateUnbounded<RecordedEvent>(new UnboundedChannelOptions { SingleReader = true });
    private readonly RevitRequests _requests;
    private readonly List<EventRow> _rows = [];
    private readonly RevitSession _session;
    private readonly SettingsFile<EventSettings> _settings;
    private readonly TimeProvider _timeProvider;

    private CancellationToken _cancellationToken;
    private bool _isSubscribed = true;
    private bool _isSubscribing;
    private Task<IReadOnlyList<EventName>>? _names;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EventRecorder" /> class.
    /// </summary>
    /// <param name="events">The contract that raises the events.</param>
    /// <param name="objectReader">The requests for the declarations of the arguments.</param>
    /// <param name="requests">The requests that wait for the end of a dialog or a command in Revit.</param>
    /// <param name="openObjects">The objects that the windows opened.</param>
    /// <param name="session">The session that reports the changes of the model.</param>
    /// <param name="settings">The events that a person excluded.</param>
    /// <param name="timeProvider">The clock of the updates of the list.</param>
    /// <param name="logger">The logger of the failures.</param>
    public EventRecorder(IEvents events, ObjectReader objectReader, RevitRequests requests, OpenObjects openObjects, RevitSession session, SettingsFile<EventSettings> settings, TimeProvider timeProvider, ILogger<EventRecorder> logger)
    {
        _events = events;
        _objectReader = objectReader;
        _requests = requests;
        _openObjects = openObjects;
        _session = session;
        _settings = settings;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    ///     An event that is raised after a change of <see cref="Rows" /> or of the events that a person selected.
    /// </summary>
    public event EventHandler? RowsChanged;

    /// <summary>
    ///     Gets the events from the newest to the oldest.
    /// </summary>
    /// <remarks>The list also contains the events that a person excluded after the recording.</remarks>
    public IReadOnlyList<EventRow> Rows => _rows;

    /// <summary>
    ///     Gets or sets a value indicating whether the list receives the events of Revit.
    /// </summary>
    [ObservableProperty]
    public partial bool IsRecording { get; set; }

    /// <summary>
    ///     Gets the message of the failure that ended the recording, or <see langword="null" /> after its next start.
    /// </summary>
    [ObservableProperty]
    public partial string? ErrorMessage { get; private set; }

    private HashSet<string> ExcludedEvents
    {
        get => field ??= [.. _settings.Current.ExcludedEvents];
        set;
    }

    /// <inheritdoc />
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        _events.Raised += OnEventsRaised;
        _settings.Changed += OnSettingsChanged;

        return base.StartAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);

        _events.Raised -= OnEventsRaised;
        _settings.Changed -= OnSettingsChanged;
    }

    /// <summary>
    ///     Reads the names of the events that a person can select.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the names in the order of the Revit API.
    /// </returns>
    /// <remarks>The application raises each event of a document for all documents. The names exclude the event of the document.</remarks>
    public async Task<IReadOnlyList<EventName>> GetNamesAsync()
    {
        try
        {
            return await (_names ??= ReadNamesAsync());
        }
        catch
        {
            _names = null;
            throw;
        }
    }

    /// <summary>
    ///     Determines whether a person selected an event.
    /// </summary>
    /// <param name="row">The event.</param>
    /// <returns><see langword="true" /> if the event is selected; otherwise, <see langword="false" />.</returns>
    public bool IsSelected(EventRow row)
    {
        return !ExcludedEvents.Contains(row.Event.Name);
    }

    /// <summary>
    ///     Removes the events from the list.
    /// </summary>
    public void Clear()
    {
        Remove(0);
        RowsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    /// <remarks>The session reports the changes of the model during the whole operation.</remarks>
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Dispatcher.UIThread.InvokeAsync(() => ReceiveAsync(stoppingToken));
    }

    partial void OnIsRecordingChanged(bool value)
    {
        if (value)
        {
            ErrorMessage = null;
        }

        Subscribe();
    }

    private async Task ReceiveAsync(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
        Subscribe();

        while (await _receivedEvents.Reader.WaitToReadAsync(cancellationToken))
        {
            await AddAsync(ReadReceivedEvents());

            await Task.Delay(UpdateInterval, _timeProvider, cancellationToken);
        }
    }

    private async Task<IReadOnlyList<EventName>> ReadNamesAsync()
    {
        var result = await _events.GetNamesAsync(_cancellationToken);

        return result.Names.Select(name => new EventName(name)).OrderBy(name => name.Sender is "Document").DistinctBy(name => name.Name).ToArray();
    }

    private void Subscribe()
    {
        _isSubscribed = false;

        if (!_isSubscribing)
        {
            _ = SubscribeAsync();
        }
    }

    private async Task SubscribeAsync()
    {
        _isSubscribing = true;

        // The button ignores a value that returns before the end of its own change, for example after an immediate error
        await Task.Yield();

        try
        {
            while (!_isSubscribed)
            {
                _isSubscribed = true;
                var names = IsRecording ? (await GetNamesAsync()).Select(name => name.FullName).Where(name => !ExcludedEvents.Contains(name)) : [];
                var request = new SubscribeRequest { Names = [.. names.Union([DocumentChangedEvent])] };

                await _requests.SendAsync(token => _events.SubscribeAsync(request, token), _cancellationToken);
            }
        }
        catch (Exception exception) when (exception is RemoteRpcException or OperationCanceledException || exception.IsConnectionClosed)
        {
            LogSubscriptionFailed(_logger, exception);
            ErrorMessage = IsRecording && !exception.IsConnectionClosed && exception is RemoteRpcException error ? error.UserMessage : null;
            IsRecording = false;
        }
        finally
        {
            _isSubscribing = false;
        }
    }

    private List<RecordedEvent> ReadReceivedEvents()
    {
        var events = new List<RecordedEvent>();
        while (_receivedEvents.Reader.TryRead(out var revitEvent))
        {
            events.Add(revitEvent);
        }

        return events;
    }

    private async Task AddAsync(List<RecordedEvent> events)
    {
        _openObjects.Add(events.Select(revitEvent => revitEvent.ObjectId).ToArray());

        var arguments = IsRecording ? await ReadDeclarationsAsync(events) : [];
        var unusedIds = new List<string>();
        var newRows = new List<EventRow>();

        foreach (var revitEvent in events)
        {
            if (!IsRecording || ExcludedEvents.Contains(revitEvent.Name))
            {
                unusedIds.Add(revitEvent.ObjectId);
            }
            else if ((newRows.LastOrDefault() ?? _rows.FirstOrDefault()) is { Event.ObjectId: var lastId } lastRow && lastRow.TryRepeat(revitEvent))
            {
                unusedIds.Add(lastId);
            }
            else
            {
                newRows.Add(new EventRow(revitEvent, arguments[revitEvent.Name]));
            }
        }

        _openObjects.Release(unusedIds);

        if (newRows.Count > 0)
        {
            newRows.Reverse();
            _rows.InsertRange(0, newRows);
            Remove(MaxRowCount);
            RowsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private async Task<Dictionary<string, EventArgumentsMembers>> ReadDeclarationsAsync(IEnumerable<RecordedEvent> events)
    {
        var arguments = new Dictionary<string, EventArgumentsMembers>();
        foreach (var revitEvent in events.DistinctBy(revitEvent => revitEvent.Name))
        {
            arguments.Add(revitEvent.Name, await ReadDeclarationsAsync(revitEvent));
        }

        return arguments;
    }

    private async Task<EventArgumentsMembers> ReadDeclarationsAsync(RecordedEvent revitEvent)
    {
        if (_arguments.TryGetValue(revitEvent.Name, out var knownArguments))
        {
            return knownArguments;
        }

        try
        {
            var arguments = EventArgumentsMembers.Create(await _objectReader.GetMembersAsync(revitEvent.ObjectId, _cancellationToken));
            _arguments.Add(revitEvent.Name, arguments);

            return arguments;
        }
        catch (Exception exception) when (exception is RemoteRpcException || exception.IsConnectionClosed)
        {
            LogDeclarationsFailed(_logger, exception, revitEvent.Name);

            return EventArgumentsMembers.Create([]) with { Failure = EventArgumentsReader.GetFailureReason(exception) };
        }
    }

    private void Remove(int startIndex)
    {
        if (_rows.Count > startIndex)
        {
            _openObjects.Release(_rows.Skip(startIndex).SelectMany(row => row.Remove()).ToArray());
            _rows.RemoveRange(startIndex, _rows.Count - startIndex);
        }
    }

    private void OnEventsRaised(object? sender, RecordedEvent revitEvent)
    {
        if (revitEvent.Name is DocumentChangedEvent)
        {
            _session.NotifyModelChanged();
        }

        _receivedEvents.Writer.TryWrite(revitEvent);
    }

    private void OnSettingsChanged(object? sender, EventArgs eventArgs)
    {
        ExcludedEvents = [.. _settings.Current.ExcludedEvents];
        RowsChanged?.Invoke(this, EventArgs.Empty);

        if (IsRecording)
        {
            Subscribe();
        }
    }

    [LoggerMessage(LogLevel.Warning, "Revit rejected the selection of the events")]
    private static partial void LogSubscriptionFailed(ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Warning, "Revit returned no members for the arguments of {EventName}")]
    private static partial void LogDeclarationsFailed(ILogger logger, Exception exception, string eventName);
}

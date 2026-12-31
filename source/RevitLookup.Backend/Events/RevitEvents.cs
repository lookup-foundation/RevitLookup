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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Events;

namespace RevitLookup.Backend.Events;

/// <summary>
///     Records the events of Revit for one client.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
internal sealed class RevitEvents<TDocument> : IEvents, IDisposable where TDocument : class
{
    private readonly IEventCallerFinder _callerFinder;
    private readonly Dictionary<string, RevitEvent> _events;
    private readonly OpenObjects<TDocument> _objects;
    private readonly IRevitObjects<TDocument> _revitObjects;
    private readonly IRevitEventSenders _senders;
    private readonly List<EventSubscription> _subscriptions = [];
    private readonly TimeProvider _timeProvider;

    private volatile bool _hasSubscribed;
    private volatile bool _isDisposed;
    private IReadOnlyList<RevitEvent> _selectedEvents = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitEvents{TDocument}" /> class.
    /// </summary>
    /// <param name="objects">The open objects of the client.</param>
    /// <param name="revitObjects">The finder of the objects of Revit.</param>
    /// <param name="senders">The objects that raise the events.</param>
    /// <param name="callerFinder">The finder of the method that causes an event.</param>
    /// <param name="timeProvider">The clock of the events.</param>
    public RevitEvents(OpenObjects<TDocument> objects, IRevitObjects<TDocument> revitObjects, IRevitEventSenders senders, IEventCallerFinder callerFinder, TimeProvider timeProvider)
    {
        _objects = objects;
        _revitObjects = revitObjects;
        _senders = senders;
        _callerFinder = callerFinder;
        _timeProvider = timeProvider;
        _events = senders.Events.ToDictionary(static revitEvent => revitEvent.Name);
    }

    /// <inheritdoc />
    /// <remarks>The Revit thread raises the event. The connection writes its messages asynchronously.</remarks>
    public event EventHandler<RecordedEvent>? Raised;

    /// <inheritdoc />
    public Task<GetEventNamesResult> GetNamesAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new GetEventNamesResult { Names = [.._events.Keys] });
    }

    /// <inheritdoc />
    /// <remarks>An event of a document applies to each open document and to each document that opens later.</remarks>
    public Task SubscribeAsync(SubscribeRequest request, CancellationToken cancellationToken)
    {
        var selectedEvents = request.Names.Distinct().Select(FindEvent).ToList();
        _hasSubscribed = true;

        return _objects.RunAsync(_ => Subscribe(selectedEvents), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>The recording stops immediately. The Revit thread removes the handlers at its next idle moment.</remarks>
    public void Dispose()
    {
        _isDisposed = true;

        if (_hasSubscribed)
        {
            _ = UnsubscribeAsync();
        }
    }

    private RevitEvent FindEvent(string name)
    {
        return _events.TryGetValue(name, out var revitEvent) ? revitEvent : throw new ContractException(new NotFoundError { MissingPart = name });
    }

    private async Task UnsubscribeAsync()
    {
        while (true)
        {
            try
            {
                await _objects.RunAsync(_ => Subscribe([]), CancellationToken.None).ConfigureAwait(false);

                return;
            }
            catch (ContractException)
            {
                // A dialog of Revit or an active command prevents the start of the request until its time limit
            }
            catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException)
            {
                // At the end of the session, the change of the senders removes the handlers
                return;
            }
        }
    }

    private IEnumerable<IReadOnlyList<RevitEvent>> Subscribe(IReadOnlyList<RevitEvent> selectedEvents)
    {
        _selectedEvents = _isDisposed ? [] : selectedEvents;
        _senders.Changed -= OnSendersChanged;

        if (_selectedEvents.Count > 0)
        {
            _senders.Changed += OnSendersChanged;
        }

        UpdateSubscriptions();

        yield return _selectedEvents;
    }

    private void OnSendersChanged(object? sender, EventArgs eventArgs)
    {
        UpdateSubscriptions();
    }

    /// <summary>
    ///     Adds and removes the handlers that differ from the selected events of the current senders.
    /// </summary>
    private void UpdateSubscriptions()
    {
        var senders = _senders.Current;

        foreach (var subscription in _subscriptions.FindAll(subscription => !_selectedEvents.Contains(subscription.Event) || !senders.Any(sender => sender == subscription.Sender)))
        {
            _subscriptions.Remove(subscription);

            if (_revitObjects.IsValid(subscription.Sender))
            {
                subscription.Remove();
            }
        }

        foreach (var sender in senders)
        {
            foreach (var revitEvent in _selectedEvents.Where(revitEvent => revitEvent.SenderType.IsInstanceOfType(sender)))
            {
                if (!_subscriptions.Exists(subscription => subscription.Event == revitEvent && subscription.Sender == sender))
                {
                    _subscriptions.Add(new EventSubscription(revitEvent, sender, Record));
                }
            }
        }
    }

    /// <summary>
    ///     Records an event in the handler of Revit.
    /// </summary>
    /// <remarks>The method doesn't read the members of the arguments. The first request for the object does.</remarks>
    private void Record(RevitEvent revitEvent, object? sender, EventArgs eventArgs)
    {
        if (_isDisposed)
        {
            return;
        }

        Raised?.Invoke(this, new RecordedEvent
        {
            Name = revitEvent.Name,
            RaisedAt = _timeProvider.GetUtcNow(),
            ObjectId = _objects.Registry.Add(new InspectedSource<TDocument>(eventArgs, sender as TDocument, revitEvent.Declaration.Name)),
            CalledFrom = _callerFinder.FindCaller()
        });
    }
}

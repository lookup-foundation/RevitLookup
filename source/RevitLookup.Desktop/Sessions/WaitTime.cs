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
using Humanizer;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Desktop.Sessions;

/// <summary>
///     Represents the time during which a dialog, a command, or a script blocks Revit.
/// </summary>
/// <remarks>The time starts when the add-in reports the reason.</remarks>
internal sealed partial class WaitTime : ObservableObject, IDisposable
{
    private const string PersonReason = "Revit responds after the active tool or dialog closes.";
    private const string ScriptReason = "Revit responds after the active script ends.";

    /// <summary>
    ///     The time between two changes of <see cref="Message" />: the smallest unit in its text.
    /// </summary>
    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(1);

    private readonly RevitSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private readonly TimeProvider _timeProvider;
    private readonly ITimer _timer;
    private long? _startTimestamp;

    /// <summary>
    ///     Initializes a new instance of the <see cref="WaitTime" /> class.
    /// </summary>
    /// <param name="session">The session with the state of Revit.</param>
    /// <param name="timeProvider">The clock that measures the time.</param>
    public WaitTime(RevitSession session, TimeProvider timeProvider)
    {
        _session = session;
        _timeProvider = timeProvider;
        _timer = timeProvider.CreateTimer(_ => _synchronizationContext.Post(_ => UpdateMessage(), null), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);

        UpdateStart();
        session.StateChanged += OnSessionStateChanged;
    }

    /// <summary>
    ///     Gets the text that explains the waiting to a person.
    /// </summary>
    /// <remarks>The text contains the time after the first second.</remarks>
    [ObservableProperty]
    public partial string Message { get; private set; } = PersonReason;

    /// <inheritdoc />
    public void Dispose()
    {
        _session.StateChanged -= OnSessionStateChanged;
        _timer.Dispose();
    }

    private void OnSessionStateChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => UpdateStart(), null);
    }

    // A command can open a dialog, and the waiting continues
    private void UpdateStart()
    {
        var isWaiting = _session.State.WaitReason is not null;
        if (isWaiting != _startTimestamp is not null)
        {
            var interval = isWaiting ? UpdateInterval : Timeout.InfiniteTimeSpan;
            _startTimestamp = isWaiting ? _timeProvider.GetTimestamp() : null;
            _timer.Change(interval, interval);
        }

        UpdateMessage();
    }

    private void UpdateMessage()
    {
        var seconds = _startTimestamp is { } startTimestamp ? Math.Floor(_timeProvider.GetElapsedTime(startTimestamp).TotalSeconds) : 0;

        var reason = _session.State.WaitReason is WaitReason.ScriptActive ? ScriptReason : PersonReason;

        Message = seconds == 0 ? reason : $"{reason} Waiting time: {TimeSpan.FromSeconds(seconds).Humanize(precision: 2, CultureInfo.InvariantCulture)}.";
    }
}

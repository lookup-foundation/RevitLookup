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

using RevitLookup.Contracts.Events;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Tests.BottomPanel.Events;

/// <summary>
///     Represents the events of an add-in that can't read or raise them until <see cref="IsFailing" /> changes.
/// </summary>
/// <param name="events">The events of the emulated add-in.</param>
internal sealed class FailingEvents(IEvents events) : IEvents
{
    /// <summary>
    ///     The message of each failed request.
    /// </summary>
    public const string Message = "The add-in could not read the events";

    /// <inheritdoc />
    public event EventHandler<RecordedEvent>? Raised
    {
        add => events.Raised += value;
        remove => events.Raised -= value;
    }

    /// <summary>
    ///     Gets or sets a value indicating whether each request fails.
    /// </summary>
    public bool IsFailing { get; set; } = true;

    /// <inheritdoc />
    public Task<GetEventNamesResult> GetNamesAsync(CancellationToken cancellationToken)
    {
        return IsFailing ? Task.FromException<GetEventNamesResult>(CreateError()) : events.GetNamesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task SubscribeAsync(SubscribeRequest request, CancellationToken cancellationToken)
    {
        return IsFailing ? Task.FromException(CreateError()) : events.SubscribeAsync(request, cancellationToken);
    }

    private static RemoteInvocationException CreateError()
    {
        return new RemoteInvocationException(Message, errorCode: 0, errorData: null);
    }
}

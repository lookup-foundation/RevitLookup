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

using System.Reflection;

namespace RevitLookup.Backend.Events;

/// <summary>
///     Represents a handler of one event of one object.
/// </summary>
/// <remarks>Only the Revit thread creates and removes a subscription.</remarks>
internal sealed class EventSubscription
{
    private static readonly MethodInfo HandlerMethod = typeof(EventSubscription).GetMethod(nameof(OnSenderRaised), BindingFlags.NonPublic | BindingFlags.Instance)!;

    private readonly Delegate _handler;
    private readonly Action<RevitEvent, object?, EventArgs> _record;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EventSubscription" /> class and adds its handler to the event.
    /// </summary>
    /// <param name="revitEvent">The event.</param>
    /// <param name="sender">The object that raises the event.</param>
    /// <param name="record">The function that receives the event, its sender, and its arguments.</param>
    public EventSubscription(RevitEvent revitEvent, object sender, Action<RevitEvent, object?, EventArgs> record)
    {
        Event = revitEvent;
        Sender = sender;
        _record = record;
        // .NET declares the type of the handler as nullable, and .NET Framework does not
        // ReSharper disable once RedundantSuppressNullableWarningExpression
        _handler = Delegate.CreateDelegate(revitEvent.Declaration.EventHandlerType!, this, HandlerMethod);
        revitEvent.Declaration.AddEventHandler(sender, _handler);
    }

    /// <summary>
    ///     Gets the event.
    /// </summary>
    public RevitEvent Event { get; }

    /// <summary>
    ///     Gets the object that raises the event.
    /// </summary>
    public object Sender { get; }

    /// <summary>
    ///     Removes the handler from the event.
    /// </summary>
    public void Remove()
    {
        Event.Declaration.RemoveEventHandler(Sender, _handler);
    }

    private void OnSenderRaised(object? sender, EventArgs eventArgs)
    {
        _record.Invoke(Event, sender, eventArgs);
    }
}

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

using System.Runtime.CompilerServices;

namespace RevitLookup.Playground.Revit.Model.Sessions;

/// <summary>
///     Represents the handlers that programs added to the events of a sample object.
/// </summary>
internal sealed class EventHandlers
{
    private readonly Dictionary<string, Delegate?> _handlers = [];

    /// <summary>
    ///     Gets the handlers of an event, or <see langword="null" /> if the event has none.
    /// </summary>
    /// <param name="name">The name of the event without its class.</param>
    public Delegate? this[string name] => _handlers.GetValueOrDefault(name);

    /// <summary>
    ///     Adds a handler to an event.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="name">The name of the event.</param>
    public void Add(Delegate? handler, [CallerMemberName] string name = "")
    {
        _handlers[name] = Delegate.Combine(this[name], handler);
    }

    /// <summary>
    ///     Removes a handler from an event.
    /// </summary>
    /// <param name="handler">The handler.</param>
    /// <param name="name">The name of the event.</param>
    public void Remove(Delegate? handler, [CallerMemberName] string name = "")
    {
        _handlers[name] = Delegate.Remove(this[name], handler);
    }
}

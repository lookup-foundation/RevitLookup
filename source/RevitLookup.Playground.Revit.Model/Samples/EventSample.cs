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

using Bogus;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace Autodesk.Revit.Samples;

/// <summary>The events with and without a handler.</summary>
public class EventSample : MethodSample
{
    internal EventSample(string name, Faker faker, SampleSession session) : base(name, faker, session)
    {
        HandledEvent += OnHandledEvent;
        StaticEvent += OnHandledEvent;
    }

    public event EventHandler? HandledEvent;
    public event EventHandler<EventArgs>? UnhandledEvent;
    public static event EventHandler? StaticEvent;

    protected void RaiseEvents()
    {
        HandledEvent?.Invoke(this, EventArgs.Empty);
        UnhandledEvent?.Invoke(this, EventArgs.Empty);
        StaticEvent?.Invoke(this, EventArgs.Empty);
    }

    private static void OnHandledEvent(object? sender, EventArgs eventArgs)
    {
    }
}

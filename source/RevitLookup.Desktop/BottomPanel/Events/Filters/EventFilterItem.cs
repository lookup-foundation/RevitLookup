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

using CommunityToolkit.Mvvm.ComponentModel;

namespace RevitLookup.Desktop.BottomPanel.Events.Filters;

/// <summary>
///     Represents an event in the filter.
/// </summary>
/// <param name="name">The name of the event.</param>
/// <param name="select">The function that selects or excludes the event.</param>
internal sealed partial class EventFilterItem(EventName name, Action<EventName, bool> select) : ObservableObject
{
    /// <summary>
    ///     Gets the name of the event.
    /// </summary>
    public EventName Event { get; } = name;

    /// <summary>
    ///     Gets or sets a value indicating whether Revit reports the event.
    /// </summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    partial void OnIsSelectedChanged(bool value)
    {
        select(Event, value);
    }
}

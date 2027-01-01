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

using System.Text.Json.Serialization;

namespace RevitLookup.Desktop.BottomPanel.Events;

/// <summary>
///     Represents the selection of the recorded events.
/// </summary>
/// <remarks>An event of a later version of Revit is recorded until a person excludes it.</remarks>
internal sealed record EventSettings
{
    /// <summary>
    ///     The events that Revit raises many times in a second.
    /// </summary>
    private static readonly string[] FrequentEvents =
    [
        "Autodesk.Revit.UI.UIApplication.Idling",
        "Autodesk.Revit.ApplicationServices.Application.ProgressChanged"
    ];

    /// <summary>
    ///     Gets or initializes the full names of the excluded events.
    /// </summary>
    public IReadOnlyList<string> ExcludedEvents { get; init; } = FrequentEvents;

    /// <summary>
    ///     Gets a value indicating whether the selection is the one of a new installation.
    /// </summary>
    [JsonIgnore]
    public bool IsDefault => ExcludedEvents.ToHashSet().SetEquals(FrequentEvents);

    /// <summary>
    ///     Selects or excludes events.
    /// </summary>
    /// <param name="fullNames">The full names of the events.</param>
    /// <param name="isSelected"><see langword="true" /> to record the events; otherwise, <see langword="false" />.</param>
    /// <returns>The <see cref="EventSettings" /> with the change.</returns>
    public EventSettings Select(IEnumerable<string> fullNames, bool isSelected)
    {
        return new EventSettings { ExcludedEvents = isSelected ? ExcludedEvents.Except(fullNames).ToArray() : ExcludedEvents.Union(fullNames).ToArray() };
    }
}

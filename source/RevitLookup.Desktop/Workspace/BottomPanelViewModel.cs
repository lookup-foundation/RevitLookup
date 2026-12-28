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
using RevitLookup.Desktop.Events;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Workspace;

/// <summary>
///     Represents the panel at the bottom, which is the same in the sections Model and Revit of one window.
/// </summary>
/// <param name="events">The events of Revit.</param>
/// <param name="settings">The size that a person selected.</param>
internal sealed partial class BottomPanelViewModel(EventsViewModel events, SettingsFile<BottomPanelSettings> settings) : ObservableObject
{
    /// <summary>
    ///     Gets the events of Revit.
    /// </summary>
    public EventsViewModel Events { get; } = events;

    /// <summary>
    ///     Gets or sets the visible content, or <see langword="null" /> if the panel is closed.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen), nameof(IsEventsOpen), nameof(IsProfilerOpen))]
    public partial BottomPanelTab? OpenTab { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the panel is visible.
    /// </summary>
    public bool IsOpen => OpenTab is not null;

    /// <summary>
    ///     Gets or sets a value indicating whether the panel shows the events.
    /// </summary>
    public bool IsEventsOpen
    {
        get => OpenTab is BottomPanelTab.Events;
        set => Toggle(BottomPanelTab.Events, value);
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the panel shows the time of the members.
    /// </summary>
    public bool IsProfilerOpen
    {
        get => OpenTab is BottomPanelTab.Profiler;
        set => Toggle(BottomPanelTab.Profiler, value);
    }

    /// <summary>
    ///     Gets or sets the height of the panel.
    /// </summary>
    public double Height
    {
        get => settings.Current.Height;
        set
        {
            settings.Update(current => current with { Height = value });
            OnPropertyChanged();
        }
    }

    /// <summary>
    ///     Attempts to cancel one operation of the panel.
    /// </summary>
    /// <returns><see langword="true" /> if the panel canceled an operation; otherwise, <see langword="false" />.</returns>
    public bool TryCancel()
    {
        return IsEventsOpen && Events.TryCancel();
    }

    private void Toggle(BottomPanelTab tab, bool isOpen)
    {
        if (isOpen)
        {
            OpenTab = tab;
        }
        else if (OpenTab == tab)
        {
            OpenTab = null;
        }
    }
}

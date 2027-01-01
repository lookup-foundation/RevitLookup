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
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Profiler;
using RevitLookup.Desktop.Settings;

namespace RevitLookup.Desktop.Windows.BottomPanel;

/// <summary>
///     Represents the panel at the bottom, which the sections of one window with an inspector have in common.
/// </summary>
/// <param name="events">The events of Revit.</param>
/// <param name="settings">The size that a person selected.</param>
internal sealed partial class BottomPanelViewModel(EventsViewModel events, SettingsFile<BottomPanelSettings> settings) : ObservableObject
{
    private readonly Dictionary<InspectorViewModel, ProfilerViewModel> _profilers = [];

    /// <summary>
    ///     Gets the events of Revit.
    /// </summary>
    public EventsViewModel Events { get; } = events;

    /// <summary>
    ///     Gets or sets a value indicating whether the visible section has the status bar and the panel.
    /// </summary>
    /// <remarks>The open tab is visible again after the return to a section with the panel.</remarks>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    public partial bool IsAvailable { get; set; }

    /// <summary>
    ///     Gets or sets the open objects whose members the visible section shows, or <see langword="null" /> if the section shows no members.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMembers), nameof(IsOpen))]
    public partial InspectorViewModel? Inspector { get; set; }

    /// <summary>
    ///     Gets or sets the tab that a person opened, or <see langword="null" /> if the panel is closed.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen), nameof(IsEventsOpen), nameof(IsProfilerOpen))]
    public partial BottomPanelTab? OpenTab { get; set; }

    /// <summary>
    ///     Gets the view model of the open tab, or <see langword="null" /> if the panel is closed.
    /// </summary>
    /// <remarks>In a section without members, the property contains the profiler of the previous section, which is visible again after the return to it.</remarks>
    [ObservableProperty]
    public partial ObservableObject? Content { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the visible section shows members, which the profiler requires.
    /// </summary>
    public bool HasMembers => Inspector is not null;

    /// <summary>
    ///     Gets a value indicating whether the panel is visible.
    /// </summary>
    public bool IsOpen => IsAvailable && (OpenTab is BottomPanelTab.Events || (OpenTab is BottomPanelTab.Profiler && HasMembers));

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
            // The copy remains correct after the record receives a second setting
            // ReSharper disable once WithExpressionModifiesAllMembers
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

    private ProfilerViewModel GetProfiler(InspectorViewModel inspector)
    {
        if (!_profilers.TryGetValue(inspector, out var profiler))
        {
            profiler = new ProfilerViewModel(inspector);
            _profilers.Add(inspector, profiler);
        }

        return profiler;
    }

    private void CloseProfilers()
    {
        foreach (var profiler in _profilers.Values)
        {
            profiler.Dispose();
        }

        _profilers.Clear();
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

    partial void OnInspectorChanged(InspectorViewModel? value)
    {
        if (OpenTab is BottomPanelTab.Profiler && value is not null)
        {
            Content = GetProfiler(value);
        }
    }

    partial void OnOpenTabChanged(BottomPanelTab? value)
    {
        Content = value switch
        {
            BottomPanelTab.Events => Events,
            BottomPanelTab.Profiler when Inspector is { } inspector => GetProfiler(inspector),
            _ => null
        };

        if (value is not BottomPanelTab.Profiler)
        {
            CloseProfilers();
        }
    }
}

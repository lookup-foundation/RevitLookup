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
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the settings and the state of the emulated Revit.
/// </summary>
/// <remarks>A change of <see cref="Version" /> starts Revit again. The other changes apply to the running Revit.</remarks>
internal sealed partial class RevitViewModel : ObservableObject, IDisposable
{
    private readonly DesktopSession _session;
    private readonly SynchronizationContext _synchronizationContext = SynchronizationContext.Current ?? new SynchronizationContext();
    private EmulatedRevit _revit;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitViewModel" /> class.
    /// </summary>
    /// <param name="session">The emulated add-in with its window process.</param>
    public RevitViewModel(DesktopSession session)
    {
        _session = session;
        _revit = session.Addin.Revit;

        Refresh();
        _revit.StateChanged += OnRevitStateChanged;
        session.Restarted += OnSessionRestarted;
    }

    /// <summary>
    ///     Gets the versions of Revit.
    /// </summary>
    public IReadOnlyList<int> Versions => EmulatedAddin.RevitVersions;

    /// <summary>
    ///     Gets the steps for the delays.
    /// </summary>
    public IReadOnlyList<TimeSpan> Durations { get; } =
    [
        TimeSpan.Zero,
        TimeSpan.FromMilliseconds(1),
        TimeSpan.FromMilliseconds(10),
        TimeSpan.FromMilliseconds(100),
        TimeSpan.FromSeconds(1)
    ];

    /// <summary>
    ///     Gets or sets the year in the name of the version.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(Features), nameof(HasThemes), nameof(ThemeIndex), nameof(VisibleTheme))]
    public partial int Version { get; set; }

    /// <summary>
    ///     Gets the name of the selected version.
    /// </summary>
    public string Title => $"Autodesk Revit {Version}";

    /// <summary>
    ///     Gets the text about the open dialog, the active command, the delays, and the errors.
    /// </summary>
    public string StateText => SwitchedOn ?? "Emulator";

    /// <summary>
    ///     Gets a value indicating whether a dialog is open, a command is active, or a delay or an error is on.
    /// </summary>
    public bool IsSwitchedOn => SwitchedOn is not null;

    /// <summary>
    ///     Gets the features of RevitLookup that require a version of Revit.
    /// </summary>
    public IReadOnlyList<RevitFeature> Features =>
    [
        new("C# scripts", HasCapability(RevitCapability.Scripts)),
        new("Dark theme", HasThemes),
        new("Selection of faces and edges", HasCapability(RevitCapability.GeometrySelection))
    ];

    /// <summary>
    ///     Gets or sets the time before Revit processes a request.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(IsSwitchedOn), nameof(HasDelay))]
    public partial TimeSpan Delay { get; set; }

    /// <summary>
    ///     Gets or sets the shortest time in which Revit reads a member.
    /// </summary>
    /// <remarks>A time above <see cref="MaximumMemberDelay" /> changes the longest time to the same value.</remarks>
    [ObservableProperty]
    public partial TimeSpan MinimumMemberDelay { get; set; }

    /// <summary>
    ///     Gets or sets the longest time in which Revit reads a member.
    /// </summary>
    /// <remarks>A time below <see cref="MinimumMemberDelay" /> changes the shortest time to the same value.</remarks>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(IsSwitchedOn), nameof(HasMemberDelay))]
    public partial TimeSpan MaximumMemberDelay { get; set; }

    /// <summary>
    ///     Gets or sets the theme in the options of Revit.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ThemeIndex), nameof(VisibleTheme))]
    public partial ThemeOption Theme { get; set; }

    /// <summary>
    ///     Gets or sets the index of the theme in the order system, light, dark.
    /// </summary>
    /// <value>The value is -1 if the version of Revit has no themes.</value>
    /// <remarks>A click with the Ctrl key on the selected tile sends -1. This value selects the tile again.</remarks>
    public int ThemeIndex
    {
        get => HasThemes ? (int)Theme : -1;
        set
        {
            if (value >= 0)
            {
                Theme = (ThemeOption)value;
            }
            else
            {
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    ///     Gets or sets the theme of the operating system.
    /// </summary>
    public RevitTheme SystemTheme
    {
        get => _revit.SystemTheme;
        set => _revit.SystemTheme = value;
    }

    /// <summary>
    ///     Gets or sets a value indicating whether a dialog blocks Revit.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(IsSwitchedOn))]
    public partial bool IsDialogOpen { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether a command of Revit is active.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(IsSwitchedOn), nameof(HasActiveCommand))]
    public partial bool IsCommandActive { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether Revit rolls back each transaction.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(IsSwitchedOn))]
    public partial bool ShouldRejectTransactions { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether Revit throws an exception when a client opens an element.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(IsSwitchedOn))]
    public partial bool ShouldFailReading { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether another add-in cancels each save.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(IsSwitchedOn))]
    public partial bool ShouldCancelSaves { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether each export fails.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(IsSwitchedOn))]
    public partial bool ShouldFailExports { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the drawing of each shape in the views fails.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(IsSwitchedOn))]
    public partial bool ShouldFailDrawing { get; set; }

    /// <summary>
    ///     Gets a value indicating whether Revit waits before it processes a request.
    /// </summary>
    public bool HasDelay => Delay > TimeSpan.Zero;

    /// <summary>
    ///     Gets a value indicating whether Revit waits before it reads a member.
    /// </summary>
    public bool HasMemberDelay => MaximumMemberDelay > TimeSpan.Zero;

    /// <summary>
    ///     Gets a value indicating whether a command other than a pick is active.
    /// </summary>
    /// <remarks>The window shows a message about a pick.</remarks>
    public bool HasActiveCommand => IsCommandActive && _session.Addin.Selection.ActivePickKind is null;

    /// <summary>
    ///     Gets a value indicating whether the version of Revit has a light and a dark theme.
    /// </summary>
    public bool HasThemes => HasCapability(RevitCapability.Theme);

    /// <summary>
    ///     Gets the theme of the control panel.
    /// </summary>
    public ThemeOption VisibleTheme => HasThemes ? Theme : ThemeOption.System;

    private string? SwitchedOn => SwitchedOnText.Create(
        [HasDelay, HasMemberDelay],
        [ShouldRejectTransactions, ShouldFailReading, ShouldFailDrawing, ShouldCancelSaves, ShouldFailExports],
        IsDialogOpen ? "open dialog" : null,
        HasActiveCommand ? "active command" : null);

    /// <inheritdoc />
    public void Dispose()
    {
        _session.Restarted -= OnSessionRestarted;
        _revit.StateChanged -= OnRevitStateChanged;
    }

    partial void OnVersionChanged(int value)
    {
        if (value != _revit.Session.RevitVersion)
        {
            _session.Restart(value, _revit.ModelSize);
        }
    }

    partial void OnDelayChanged(TimeSpan value)
    {
        _revit.Delay = value;
    }

    partial void OnMinimumMemberDelayChanged(TimeSpan value)
    {
        if (MaximumMemberDelay < value)
        {
            MaximumMemberDelay = value;
        }

        ApplyMemberDelay();
    }

    partial void OnMaximumMemberDelayChanged(TimeSpan value)
    {
        if (MinimumMemberDelay > value)
        {
            MinimumMemberDelay = value;
        }

        ApplyMemberDelay();
    }

    partial void OnThemeChanged(ThemeOption value)
    {
        _session.ChangeTheme(value);
    }

    partial void OnIsDialogOpenChanged(bool value)
    {
        _revit.IsDialogOpen = value;
    }

    partial void OnIsCommandActiveChanged(bool value)
    {
        _revit.IsCommandActive = value;
    }

    partial void OnShouldRejectTransactionsChanged(bool value)
    {
        _revit.Session.ShouldRejectTransactions = value;
    }

    partial void OnShouldFailReadingChanged(bool value)
    {
        _revit.Session.ShouldFailReading = value;
    }

    partial void OnShouldCancelSavesChanged(bool value)
    {
        _revit.Session.ShouldCancelSaves = value;
    }

    partial void OnShouldFailExportsChanged(bool value)
    {
        _revit.Session.ShouldFailExports = value;
    }

    partial void OnShouldFailDrawingChanged(bool value)
    {
        _revit.ShouldFailDrawing = value;
    }

    [RelayCommand]
    private void Restart()
    {
        _session.Restart();
    }

    [RelayCommand]
    private void Reset()
    {
        Delay = TimeSpan.Zero;
        MaximumMemberDelay = TimeSpan.Zero;
        IsDialogOpen = false;
        ShouldRejectTransactions = false;
        ShouldFailReading = false;
        ShouldCancelSaves = false;
        ShouldFailExports = false;
        ShouldFailDrawing = false;

        // The end of the command cancels a pick
        if (HasActiveCommand)
        {
            IsCommandActive = false;
        }
    }

    private bool HasCapability(RevitCapability capability)
    {
        return EmulatedSession.GetCapabilities(Version).Contains(capability);
    }

    private void OnSessionRestarted(object? sender, EventArgs eventArgs)
    {
        _revit.StateChanged -= OnRevitStateChanged;
        _revit = _session.Addin.Revit;
        _revit.StateChanged += OnRevitStateChanged;

        Refresh();
    }

    private void OnRevitStateChanged(object? sender, EventArgs eventArgs)
    {
        _synchronizationContext.Post(_ => Refresh(), state: null);
    }

    private void ApplyMemberDelay()
    {
        _revit.Session.MemberDelay = new MemberDelay { Minimum = MinimumMemberDelay, Maximum = MaximumMemberDelay };
    }

    private void Refresh()
    {
        var memberDelay = _revit.Session.MemberDelay;

        Version = _revit.Session.RevitVersion;
        Delay = _revit.Delay;
        MinimumMemberDelay = memberDelay.Minimum;
        MaximumMemberDelay = memberDelay.Maximum;
        Theme = _revit.ThemeOption;
        IsDialogOpen = _revit.IsDialogOpen;
        IsCommandActive = _revit.IsCommandActive;
        ShouldRejectTransactions = _revit.Session.ShouldRejectTransactions;
        ShouldFailReading = _revit.Session.ShouldFailReading;
        ShouldCancelSaves = _revit.Session.ShouldCancelSaves;
        ShouldFailExports = _revit.Session.ShouldFailExports;
        ShouldFailDrawing = _revit.ShouldFailDrawing;
    }
}

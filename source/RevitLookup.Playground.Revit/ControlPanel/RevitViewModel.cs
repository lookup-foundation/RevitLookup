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
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Sessions;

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
    ///     Gets the text about the open dialog, the active command, the delays, and the errors, or <see langword="null" /> if all of them are off.
    /// </summary>
    public string? StateText => SwitchedOnText.Create(
        [HasDelay, HasMemberDelay],
        [ShouldRejectTransactions, ShouldFailReading, ShouldFailDrawing, ShouldCancelSaves, ShouldFailExports],
        IsDialogOpen ? "open dialog" : null,
        HasActiveCommand ? "active command" : null);

    /// <summary>
    ///     Gets a value indicating whether a dialog is open, a command is active, or a delay or an error is on.
    /// </summary>
    public bool IsSwitchedOn => StateText is not null;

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
    public TimeSpan Delay
    {
        get => _revit.Settings.Delay;
        set => ChangeSettings(_revit.Settings with { Delay = value });
    }

    /// <summary>
    ///     Gets or sets the shortest time in which Revit reads a member.
    /// </summary>
    /// <remarks>A time above <see cref="MaximumMemberDelay" /> changes the longest time to the same value.</remarks>
    public TimeSpan MinimumMemberDelay
    {
        get => _revit.Settings.MemberDelay.Minimum;
        set => ChangeSettings(_revit.Settings with { MemberDelay = new MemberDelay { Minimum = value, Maximum = value > MaximumMemberDelay ? value : MaximumMemberDelay } });
    }

    /// <summary>
    ///     Gets or sets the longest time in which Revit reads a member.
    /// </summary>
    /// <remarks>A time below <see cref="MinimumMemberDelay" /> changes the shortest time to the same value.</remarks>
    public TimeSpan MaximumMemberDelay
    {
        get => _revit.Settings.MemberDelay.Maximum;
        set => ChangeSettings(_revit.Settings with { MemberDelay = new MemberDelay { Minimum = value < MinimumMemberDelay ? value : MinimumMemberDelay, Maximum = value } });
    }

    /// <summary>
    ///     Gets or sets the theme in the options of Revit.
    /// </summary>
    public ThemeOption Theme
    {
        get => _revit.Settings.ThemeOption;
        set
        {
            if (value != Theme)
            {
                _session.ChangeTheme(value);
                RaiseSettingsChanged();
            }
        }
    }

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
        get => _revit.Settings.SystemTheme;
        set => ChangeSettings(_revit.Settings with { SystemTheme = value });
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
    public bool ShouldRejectTransactions
    {
        get => _revit.Settings.ShouldRejectTransactions;
        set => ChangeSettings(_revit.Settings with { ShouldRejectTransactions = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether Revit throws an exception when a client opens an element.
    /// </summary>
    public bool ShouldFailReading
    {
        get => _revit.Settings.ShouldFailReading;
        set => ChangeSettings(_revit.Settings with { ShouldFailReading = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether another add-in cancels each save.
    /// </summary>
    public bool ShouldCancelSaves
    {
        get => _revit.Settings.ShouldCancelSaves;
        set => ChangeSettings(_revit.Settings with { ShouldCancelSaves = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether each export fails.
    /// </summary>
    public bool ShouldFailExports
    {
        get => _revit.Settings.ShouldFailExports;
        set => ChangeSettings(_revit.Settings with { ShouldFailExports = value });
    }

    /// <summary>
    ///     Gets or sets a value indicating whether the drawing of each shape in the views fails.
    /// </summary>
    public bool ShouldFailDrawing
    {
        get => _revit.Settings.ShouldFailDrawing;
        set => ChangeSettings(_revit.Settings with { ShouldFailDrawing = value });
    }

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
            _session.Restart(value);
        }
    }

    partial void OnIsDialogOpenChanged(bool value)
    {
        _revit.IsDialogOpen = value;
    }

    partial void OnIsCommandActiveChanged(bool value)
    {
        _revit.IsCommandActive = value;
    }

    [RelayCommand]
    private void Restart()
    {
        _session.Restart();
    }

    [RelayCommand]
    private void Reset()
    {
        ChangeSettings(new EmulatorSettings { ThemeOption = Theme, SystemTheme = SystemTheme });
        IsDialogOpen = false;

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

    private void ChangeSettings(EmulatorSettings settings)
    {
        if (settings != _revit.Settings)
        {
            _revit.Settings = settings;
            RaiseSettingsChanged();
        }
    }

    private void Refresh()
    {
        Version = _revit.Session.RevitVersion;
        IsDialogOpen = _revit.IsDialogOpen;
        IsCommandActive = _revit.IsCommandActive;
        RaiseSettingsChanged();
    }

    private void RaiseSettingsChanged()
    {
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(IsSwitchedOn));
        OnPropertyChanged(nameof(Delay));
        OnPropertyChanged(nameof(HasDelay));
        OnPropertyChanged(nameof(MinimumMemberDelay));
        OnPropertyChanged(nameof(MaximumMemberDelay));
        OnPropertyChanged(nameof(HasMemberDelay));
        OnPropertyChanged(nameof(Theme));
        OnPropertyChanged(nameof(ThemeIndex));
        OnPropertyChanged(nameof(VisibleTheme));
        OnPropertyChanged(nameof(ShouldRejectTransactions));
        OnPropertyChanged(nameof(ShouldFailReading));
        OnPropertyChanged(nameof(ShouldFailDrawing));
        OnPropertyChanged(nameof(ShouldCancelSaves));
        OnPropertyChanged(nameof(ShouldFailExports));
    }
}

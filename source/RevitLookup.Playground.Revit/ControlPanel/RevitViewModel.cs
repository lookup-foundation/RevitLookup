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

using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the settings and the state of the emulated Revit.
/// </summary>
/// <remarks>A change of the version or of the model starts Revit again. The other changes apply to the running Revit.</remarks>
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

        Version = _revit.Session.RevitVersion;
        ModelSize = _revit.ModelSize;
        Refresh();

        _revit.StateChanged += OnRevitStateChanged;
    }

    /// <summary>
    ///     Gets the versions of Revit.
    /// </summary>
    public IReadOnlyList<int> Versions => EmulatedAddin.RevitVersions;

    /// <summary>
    ///     Gets the sizes of the document.
    /// </summary>
    public IReadOnlyList<ModelSize> ModelSizes { get; } = Enum.GetValues<ModelSize>();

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
    ///     Gets the themes in the options of Revit.
    /// </summary>
    public IReadOnlyList<ThemeOption> Themes { get; } = Enum.GetValues<ThemeOption>();

    /// <summary>
    ///     Gets or sets the year in the name of the version.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasThemes), nameof(VisibleTheme), nameof(ThemeText))]
    public partial int Version { get; set; }

    /// <summary>
    ///     Gets or sets the size of the document.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ModelText))]
    public partial ModelSize ModelSize { get; set; }

    /// <summary>
    ///     Gets or sets the time before Revit processes a request.
    /// </summary>
    [ObservableProperty]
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
    public partial TimeSpan MaximumMemberDelay { get; set; }

    /// <summary>
    ///     Gets or sets the theme in the options of Revit.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibleTheme))]
    public partial ThemeOption Theme { get; set; }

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
    public partial bool IsDialogOpen { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether a command of Revit is active.
    /// </summary>
    [ObservableProperty]
    public partial bool IsCommandActive { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether Revit rolls back each transaction.
    /// </summary>
    [ObservableProperty]
    public partial bool ShouldRejectTransactions { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether Revit throws an exception when a client opens an element.
    /// </summary>
    [ObservableProperty]
    public partial bool ShouldFailReading { get; set; }

    /// <summary>
    ///     Gets or sets a value indicating whether the drawing of each shape in the views fails.
    /// </summary>
    [ObservableProperty]
    public partial bool ShouldFailDrawing { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the version of Revit has a light and a dark theme.
    /// </summary>
    public bool HasThemes => EmulatedSession.GetCapabilities(Version).Contains(RevitCapability.Theme);

    /// <summary>
    ///     Gets the theme of the control panel.
    /// </summary>
    public ThemeOption VisibleTheme => HasThemes ? Theme : ThemeOption.System;

    /// <summary>
    ///     Gets the text about the size of the document.
    /// </summary>
    public string ModelText => string.Create(CultureInfo.InvariantCulture, $"{SampleCategory.GetModelElementCount(ModelSize):N0} model elements");

    /// <summary>
    ///     Gets the text about the effect of the theme.
    /// </summary>
    public string ThemeText => HasThemes ? "Changes the theme of Revit and the window." : "Before Revit 2024, the window follows the system theme.";

    /// <inheritdoc />
    public void Dispose()
    {
        _revit.StateChanged -= OnRevitStateChanged;
    }

    partial void OnVersionChanged(int value)
    {
        if (value != _revit.Session.RevitVersion)
        {
            Restart();
        }
    }

    partial void OnModelSizeChanged(ModelSize value)
    {
        if (value != _revit.ModelSize)
        {
            Restart();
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

    partial void OnShouldFailDrawingChanged(bool value)
    {
        _revit.ShouldFailDrawing = value;
    }

    [RelayCommand]
    private void Restart()
    {
        _revit.StateChanged -= OnRevitStateChanged;
        _session.Restart(Version, ModelSize);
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

        Delay = _revit.Delay;
        MinimumMemberDelay = memberDelay.Minimum;
        MaximumMemberDelay = memberDelay.Maximum;
        Theme = _revit.ThemeOption;
        IsDialogOpen = _revit.IsDialogOpen;
        IsCommandActive = _revit.IsCommandActive;
        ShouldRejectTransactions = _revit.Session.ShouldRejectTransactions;
        ShouldFailReading = _revit.Session.ShouldFailReading;
        ShouldFailDrawing = _revit.ShouldFailDrawing;
    }
}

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

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Desktop;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Sessions;

namespace RevitLookup.Playground.ControlPanel;

/// <summary>
///     Represents the settings and the state of the emulated Revit.
/// </summary>
/// <remarks>A change of the version or of the model starts Revit again. The other changes apply to the running Revit.</remarks>
internal sealed partial class RevitViewModel : ObservableObject, IDisposable
{
    private static readonly ReadOnlyDictionary<string, TimeSpan> SlowGeometry = new(new Dictionary<string, TimeSpan> { ["Geometry"] = TimeSpan.FromSeconds(10) });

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
    ///     Gets the delays of the responses.
    /// </summary>
    public IReadOnlyList<ResponseDelay> Delays { get; } = Enum.GetValues<ResponseDelay>();

    /// <summary>
    ///     Gets the themes of Revit.
    /// </summary>
    public IReadOnlyList<RevitTheme> Themes { get; } = [RevitTheme.Light, RevitTheme.Dark];

    /// <summary>
    ///     Gets or sets the year in the name of the version.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasThemes))]
    public partial int Version { get; set; }

    /// <summary>
    ///     Gets or sets the size of the document.
    /// </summary>
    [ObservableProperty]
    public partial ModelSize ModelSize { get; set; }

    /// <summary>
    ///     Gets or sets the delay of the responses.
    /// </summary>
    [ObservableProperty]
    public partial ResponseDelay Delay { get; set; }

    /// <summary>
    ///     Gets or sets the theme of the user interface.
    /// </summary>
    [ObservableProperty]
    public partial RevitTheme Theme { get; set; }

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
    ///     Gets or sets a value indicating whether Revit reads the geometry of an element longer than the other members.
    /// </summary>
    [ObservableProperty]
    public partial bool IsGeometrySlow { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the version of Revit has a dark theme.
    /// </summary>
    public bool HasThemes => EmulatedSession.GetCapabilities(Version).Contains(RevitCapability.Theme);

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

    partial void OnDelayChanged(ResponseDelay value)
    {
        _revit.Delay = value;
    }

    partial void OnThemeChanged(RevitTheme value)
    {
        _revit.Theme = value;
    }

    partial void OnIsDialogOpenChanged(bool value)
    {
        _revit.IsDialogOpen = value;
    }

    partial void OnIsCommandActiveChanged(bool value)
    {
        _revit.IsCommandActive = value;
    }

    partial void OnIsGeometrySlowChanged(bool value)
    {
        _revit.MemberDurations = value ? SlowGeometry : ReadOnlyDictionary<string, TimeSpan>.Empty;
    }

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

    private void Refresh()
    {
        Delay = _revit.Delay;
        Theme = _revit.Theme;
        IsDialogOpen = _revit.IsDialogOpen;
        IsCommandActive = _revit.IsCommandActive;
        IsGeometrySlow = _revit.MemberDurations.Count > 0;
    }
}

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
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Updates;

namespace RevitLookup.Playground.Revit.ControlPanel;

/// <summary>
///     Represents the emulated GitHub with the releases of RevitLookup.
/// </summary>
/// <remarks>The settings remain the same after a restart of Revit.</remarks>
internal sealed class GitHubViewModel : ObservableObject, IDisposable
{
    private readonly DesktopSession _session;
    private readonly EmulatedUpdates _updates;

    /// <summary>
    ///     Initializes a new instance of the <see cref="GitHubViewModel" /> class.
    /// </summary>
    /// <param name="session">The emulated add-in with its update.</param>
    public GitHubViewModel(DesktopSession session)
    {
        _session = session;
        _updates = session.Updates;
        _session.Restarted += OnSessionRestarted;
    }

    /// <summary>
    ///     Gets the steps for <see cref="Delay" />.
    /// </summary>
    public IReadOnlyList<TimeSpan> Durations { get; } =
    [
        TimeSpan.Zero,
        TimeSpan.FromSeconds(1),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(10)
    ];

    /// <summary>
    ///     Gets the failures of an update.
    /// </summary>
    public IReadOnlyList<UpdateErrorOption> Errors { get; } = Enum.GetValues<UpdateErrorOption>();

    /// <summary>
    ///     Gets the kinds of the installation of RevitLookup.
    /// </summary>
    public IReadOnlyList<InstallationKind> InstallationKinds { get; } = Enum.GetValues<InstallationKind>();

    /// <summary>
    ///     Gets or sets a value indicating whether a later version of RevitLookup is published.
    /// </summary>
    public bool HasNewVersion
    {
        get => _updates.HasNewVersion;
        set => SetProperty(_updates.HasNewVersion, value, _updates, static (updates, hasNewVersion) => updates.HasNewVersion = hasNewVersion);
    }

    /// <summary>
    ///     Gets or sets the time of a response and of a complete download.
    /// </summary>
    public TimeSpan Delay
    {
        get => _updates.Delay;
        set => SetProperty(_updates.Delay, value, _updates, static (updates, delay) => updates.Delay = delay);
    }

    /// <summary>
    ///     Gets or sets the failure of an update.
    /// </summary>
    public UpdateErrorOption Error
    {
        get => _updates.Error;
        set => SetProperty(_updates.Error, value, _updates, static (updates, error) => updates.Error = error);
    }

    /// <summary>
    ///     Gets or sets the kind of the installation of RevitLookup.
    /// </summary>
    public InstallationKind InstallationKind
    {
        get => _updates.InstallationKind;
        set => SetProperty(_updates.InstallationKind, value, _updates, static (updates, installationKind) => updates.InstallationKind = installationKind);
    }

    /// <summary>
    ///     Gets the text about the installed version of RevitLookup.
    /// </summary>
    public string InstalledText => $"RevitLookup {_updates.InstalledVersion} is installed.";

    /// <inheritdoc />
    public void Dispose()
    {
        _session.Restarted -= OnSessionRestarted;
    }

    private void OnSessionRestarted(object? sender, EventArgs eventArgs)
    {
        OnPropertyChanged(nameof(InstalledText));
    }
}

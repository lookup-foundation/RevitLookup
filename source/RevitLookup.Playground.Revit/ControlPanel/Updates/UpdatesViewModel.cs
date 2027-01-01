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

using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.GitHub.Settings;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Model.Updates;
using RevitLookup.Playground.Revit.Updates;
using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Releases;

namespace RevitLookup.Playground.Revit.ControlPanel.Updates;

/// <summary>
///     Represents the releases on the emulated GitHub and the installation of the emulated RevitLookup.
/// </summary>
/// <remarks>The settings remain the same after a restart of Revit.</remarks>
internal sealed partial class UpdatesViewModel : ObservableObject, IDisposable
{
    private readonly GitHubSettingsClient _client;
    private readonly ILogger<UpdatesViewModel> _logger;
    private readonly DesktopSession _session;
    private readonly EmulatedUpdates _updates;
    private bool _areSettingsChanged;
    private Task _request;

    /// <summary>
    ///     Initializes a new instance of the <see cref="UpdatesViewModel" /> class.
    /// </summary>
    /// <param name="session">The emulated add-in with its installation.</param>
    /// <param name="client">The client of the emulated GitHub.</param>
    /// <param name="logger">The logger of the failed requests.</param>
    public UpdatesViewModel(DesktopSession session, GitHubSettingsClient client, ILogger<UpdatesViewModel> logger)
    {
        _client = client;
        _logger = logger;
        _session = session;
        _updates = session.Updates;
        InstallationTime = _updates.InstallationTime;
        InstallationError = _updates.InstallationError;
        RefreshVersions();

        _session.Restarted += OnSessionChanged;
        _session.InstalledProductChanged += OnSessionChanged;
        _request = ReadSettingsAsync();
    }

    /// <summary>
    ///     Gets the steps for <see cref="Delay" /> and <see cref="InstallationTime" />.
    /// </summary>
    public IReadOnlyList<TimeSpan> Durations { get; } =
    [
        TimeSpan.Zero,
        TimeSpan.FromSeconds(1),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(10)
    ];

    /// <summary>
    ///     Gets the errors of a response.
    /// </summary>
    public IReadOnlyList<ResponseError> Errors { get; } = Enum.GetValues<ResponseError>();

    /// <summary>
    ///     Gets the versions of RevitLookup with an installer.
    /// </summary>
    public IReadOnlyList<ReleaseVersion> Versions { get; } = [ReleaseCatalog.FirstVersion, ReleaseCatalog.NewVersion];

    /// <summary>
    ///     Gets the kinds of the installation of RevitLookup.
    /// </summary>
    public IReadOnlyList<InstallationKind> InstallationKinds { get; } = Enum.GetValues<InstallationKind>();

    /// <summary>
    ///     Gets the errors of an installation.
    /// </summary>
    public IReadOnlyList<InstallationError> InstallationErrors { get; } = Enum.GetValues<InstallationError>();

    /// <summary>
    ///     Gets a value indicating whether the last request to the server failed.
    /// </summary>
    [ObservableProperty]
    public partial bool IsDisconnected { get; private set; }

    /// <summary>
    ///     Gets the state of the update.
    /// </summary>
    public string Title => (IsRestartRequired, IsUpdateAvailable) switch
    {
        (true, _) => $"RevitLookup {InstalledVersion} is installed",
        (_, true) => $"RevitLookup {LatestVersion} is available",
        _ => "RevitLookup is up to date"
    };

    /// <summary>
    ///     Gets the text about the delays and the errors, or <see langword="null" /> if all of them are off.
    /// </summary>
    public string? StateText => EnabledSettingsText.Create([HasDelay, HasInstallationTime], [HasError, HasInstallationError]);

    /// <summary>
    ///     Gets a value indicating whether a delay or an error is on.
    /// </summary>
    public bool HasEnabledSettings => StateText is not null;

    /// <summary>
    ///     Gets or sets the latest version of RevitLookup on GitHub.
    /// </summary>
    public ReleaseVersion LatestVersion
    {
        get => Settings.HasNewVersion ? ReleaseCatalog.NewVersion : ReleaseCatalog.FirstVersion;
        set => ChangeSettings(Settings with { HasNewVersion = value == ReleaseCatalog.NewVersion });
    }

    /// <summary>
    ///     Gets or sets the time of a response and of a complete download.
    /// </summary>
    public TimeSpan Delay
    {
        get => Settings.Delay;
        set => ChangeSettings(Settings with { Delay = value });
    }

    /// <summary>
    ///     Gets a value indicating whether the server waits before it sends a response.
    /// </summary>
    public bool HasDelay => Delay > TimeSpan.Zero;

    /// <summary>
    ///     Gets or sets the error of the responses.
    /// </summary>
    public ResponseError Error
    {
        get => Settings.Error;
        set => ChangeSettings(Settings with { Error = value });
    }

    /// <summary>
    ///     Gets a value indicating whether the responses have an error.
    /// </summary>
    public bool HasError => Error is not ResponseError.None;

    /// <summary>
    ///     Gets or sets the version of the installed files.
    /// </summary>
    public ReleaseVersion InstalledVersion
    {
        get => InstalledProduct.Version;
        set => ChangeInstalledProduct(_updates.InstalledProduct with { Version = value });
    }

    /// <summary>
    ///     Gets the version that the open Revit loaded at its start.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title), nameof(IsRestartRequired))]
    public partial ReleaseVersion LoadedVersion { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether <see cref="LatestVersion" /> is later than <see cref="InstalledVersion" />.
    /// </summary>
    public bool IsUpdateAvailable => LatestVersion.CompareTo(InstalledVersion) > 0;

    /// <summary>
    ///     Gets a value indicating whether the next Revit loads another version.
    /// </summary>
    public bool IsRestartRequired => InstalledVersion != LoadedVersion;

    /// <summary>
    ///     Gets or sets the kind of the installation of RevitLookup.
    /// </summary>
    public InstallationKind InstallationKind
    {
        get => InstalledProduct.Kind;
        set => ChangeInstalledProduct(_updates.InstalledProduct with { Kind = value });
    }

    /// <summary>
    ///     Gets or sets the time of an installation.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInstallationTime), nameof(StateText), nameof(HasEnabledSettings))]
    public partial TimeSpan InstallationTime { get; set; }

    /// <summary>
    ///     Gets a value indicating whether an installation takes time.
    /// </summary>
    public bool HasInstallationTime => InstallationTime > TimeSpan.Zero;

    /// <summary>
    ///     Gets or sets the error of the next installation.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInstallationError), nameof(StateText), nameof(HasEnabledSettings))]
    public partial InstallationError InstallationError { get; set; }

    /// <summary>
    ///     Gets a value indicating whether the next installation fails.
    /// </summary>
    public bool HasInstallationError => InstallationError is not InstallationError.None;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LatestVersion), nameof(IsUpdateAvailable), nameof(Title), nameof(Delay), nameof(HasDelay), nameof(Error), nameof(HasError), nameof(StateText), nameof(HasEnabledSettings))]
    private partial GitHubSettings Settings { get; set; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(InstalledVersion), nameof(InstallationKind), nameof(IsUpdateAvailable), nameof(IsRestartRequired), nameof(Title))]
    private partial InstalledProduct InstalledProduct { get; set; }

    /// <inheritdoc />
    public void Dispose()
    {
        _session.Restarted -= OnSessionChanged;
        _session.InstalledProductChanged -= OnSessionChanged;
    }

    partial void OnInstallationTimeChanged(TimeSpan value)
    {
        _updates.InstallationTime = value;
    }

    partial void OnInstallationErrorChanged(InstallationError value)
    {
        _updates.InstallationError = value;
    }

    [RelayCommand]
    private Task RestartAsync()
    {
        return _session.RestartAsync();
    }

    [RelayCommand]
    private void Reset()
    {
        ChangeSettings(Settings with { Delay = TimeSpan.Zero, Error = ResponseError.None });
        InstallationTime = TimeSpan.Zero;
        InstallationError = InstallationError.None;
    }

    [RelayCommand]
    private Task ClearCacheAsync()
    {
        return _updates.ClearCacheAsync();
    }

    private async Task ReadSettingsAsync()
    {
        try
        {
            var settings = await _client.ReadAsync(CancellationToken.None);
            if (!_areSettingsChanged)
            {
                Settings = settings;
            }
        }
        catch (Exception exception)
        {
            LogReadFailed(exception);
            IsDisconnected = true;
        }
    }

    private void ChangeSettings(GitHubSettings settings)
    {
        if (settings == Settings)
        {
            return;
        }

        _areSettingsChanged = true;
        Settings = settings;
        _request = WriteSettingsAsync(_request, settings);
    }

    private void ChangeInstalledProduct(InstalledProduct product)
    {
        _updates.InstalledProduct = product;
        RefreshVersions();
    }

    private async Task WriteSettingsAsync(Task previousRequest, GitHubSettings settings)
    {
        await previousRequest;

        try
        {
            await _client.WriteAsync(settings, CancellationToken.None);
            IsDisconnected = false;
        }
        catch (Exception exception)
        {
            LogWriteFailed(exception);
            IsDisconnected = true;
        }
    }

    private void OnSessionChanged(object? sender, EventArgs eventArgs)
    {
        RefreshVersions();
    }

    [MemberNotNull(nameof(InstalledProduct))]
    private void RefreshVersions()
    {
        InstalledProduct = _updates.InstalledProduct;
        LoadedVersion = _updates.LoadedVersion;
    }

    [LoggerMessage(LogLevel.Warning, "Settings of the emulated GitHub could not be read")]
    private partial void LogReadFailed(Exception exception);

    [LoggerMessage(LogLevel.Warning, "Settings of the emulated GitHub could not be replaced")]
    private partial void LogWriteFailed(Exception exception);
}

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
    private Task _request;
    private GitHubSettings? _settings;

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
        _session.Restarted += OnSessionRestarted;
        _updates.InstalledProductChanged += OnInstalledProductChanged;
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
    public string? StateText => SwitchedOnText.Create([HasDelay, HasInstallationTime], [HasError, HasInstallationError]);

    /// <summary>
    ///     Gets a value indicating whether a delay or an error is on.
    /// </summary>
    public bool IsSwitchedOn => StateText is not null;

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
        get => _updates.InstalledProduct.Version;
        set => _updates.InstalledProduct = _updates.InstalledProduct with { Version = value };
    }

    /// <summary>
    ///     Gets the version that the open Revit loaded at its start.
    /// </summary>
    public ReleaseVersion LoadedVersion => _updates.LoadedVersion;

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
        get => _updates.InstalledProduct.Kind;
        set => _updates.InstalledProduct = _updates.InstalledProduct with { Kind = value };
    }

    /// <summary>
    ///     Gets or sets the time of an installation.
    /// </summary>
    public TimeSpan InstallationTime
    {
        get => _updates.InstallationTime;
        set
        {
            _updates.InstallationTime = value;
            RaiseDelaysAndErrorsChanged();
        }
    }

    /// <summary>
    ///     Gets a value indicating whether an installation takes time.
    /// </summary>
    public bool HasInstallationTime => InstallationTime > TimeSpan.Zero;

    /// <summary>
    ///     Gets or sets the error of the next installation.
    /// </summary>
    public InstallationError InstallationError
    {
        get => _updates.InstallationError;
        set
        {
            _updates.InstallationError = value;
            RaiseDelaysAndErrorsChanged();
        }
    }

    /// <summary>
    ///     Gets a value indicating whether the next installation fails.
    /// </summary>
    public bool HasInstallationError => InstallationError is not InstallationError.None;

    private GitHubSettings Settings => _settings ?? new GitHubSettings();

    /// <inheritdoc />
    public void Dispose()
    {
        _session.Restarted -= OnSessionRestarted;
        _updates.InstalledProductChanged -= OnInstalledProductChanged;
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
            if (_settings is null)
            {
                _settings = settings;
                RaiseDelaysAndErrorsChanged();
                RaiseVersionsChanged();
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

        _settings = settings;
        RaiseDelaysAndErrorsChanged();
        RaiseVersionsChanged();

        _request = WriteSettingsAsync(_request, settings);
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

    private void OnSessionRestarted(object? sender, EventArgs eventArgs)
    {
        RaiseVersionsChanged();
    }

    private void OnInstalledProductChanged(object? sender, EventArgs eventArgs)
    {
        RaiseVersionsChanged();
    }

    private void RaiseDelaysAndErrorsChanged()
    {
        OnPropertyChanged(nameof(StateText));
        OnPropertyChanged(nameof(IsSwitchedOn));
        OnPropertyChanged(nameof(Delay));
        OnPropertyChanged(nameof(HasDelay));
        OnPropertyChanged(nameof(Error));
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(InstallationTime));
        OnPropertyChanged(nameof(HasInstallationTime));
        OnPropertyChanged(nameof(InstallationError));
        OnPropertyChanged(nameof(HasInstallationError));
    }

    private void RaiseVersionsChanged()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(LatestVersion));
        OnPropertyChanged(nameof(InstalledVersion));
        OnPropertyChanged(nameof(LoadedVersion));
        OnPropertyChanged(nameof(IsUpdateAvailable));
        OnPropertyChanged(nameof(IsRestartRequired));
        OnPropertyChanged(nameof(InstallationKind));
    }

    [LoggerMessage(LogLevel.Warning, "Settings of the emulated GitHub could not be read")]
    private partial void LogReadFailed(Exception exception);

    [LoggerMessage(LogLevel.Warning, "Settings of the emulated GitHub could not be replaced")]
    private partial void LogWriteFailed(Exception exception);
}

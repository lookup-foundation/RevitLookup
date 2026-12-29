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

using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Updates;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Playground.Revit.Updates;

/// <summary>
///     Represents the background process and the updater of an emulated installation.
/// </summary>
/// <remarks>The service of the update is real. It uses a temporary folder, no network, and no Windows Installer.</remarks>
internal sealed class EmulatedUpdates : ISignatureVerifier, IRevitProcesses, IUpdater, IDisposable
{
    /// <summary>
    ///     The code <c>ERROR_INSTALL_FAILURE</c> of Windows Installer.
    /// </summary>
    private const int InstallationErrorCode = 1603;

    /// <summary>
    ///     The code <c>ERROR_INSTALL_USEREXIT</c> of Windows Installer.
    /// </summary>
    private const int UserExitErrorCode = 1602;

    // The timeout of SessionRegistration
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(15);

    private readonly Lazy<DirectoryInfo> _folder = new(static () => Directory.CreateTempSubdirectory("RevitLookup.Playground.Revit."));
    private readonly Dictionary<int, ReleaseVersion> _installedVersions = [];
    private readonly ILogger _logger;
    private readonly TimeProvider _timeProvider;
    private TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private UpdateRelay _relay;
    private EmulatedReleases _releases;
    private int _revitVersion;
    private UpdateService? _service;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedUpdates" /> class.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <param name="timeProvider">The clock of the delays and the timeouts.</param>
    /// <param name="logger">The logger of the failures.</param>
    public EmulatedUpdates(int revitVersion, TimeProvider timeProvider, ILogger logger)
    {
        _revitVersion = revitVersion;
        _timeProvider = timeProvider;
        _logger = logger;
        _releases = new EmulatedReleases(revitVersion, timeProvider);
        _relay = new UpdateRelay(ConnectionTimeout, timeProvider);

        StartService();
    }

    /// <summary>
    ///     Gets the implementation of the contract for the open Revit.
    /// </summary>
    public IUpdates Contract => _relay;

    /// <summary>
    ///     Gets the installed version of RevitLookup.
    /// </summary>
    public string InstalledVersion => GetInstalledVersion().ToString();

    /// <summary>
    ///     Gets or sets a value indicating whether GitHub has a later release.
    /// </summary>
    /// <remarks>A change starts a check.</remarks>
    public bool HasNewVersion
    {
        get => _releases.HasNewVersion;
        set
        {
            _releases.HasNewVersion = value;
            _service?.CheckAsync(CancellationToken.None);
        }
    }

    /// <summary>
    ///     Gets or sets the kind of the installation.
    /// </summary>
    /// <remarks>A change replaces the background process.</remarks>
    public InstallationKind InstallationKind
    {
        get;
        set
        {
            StopService();
            field = value;
            StartService();
        }
    }

    /// <summary>
    ///     Gets or sets the time of each step of the update.
    /// </summary>
    public TimeSpan Delay
    {
        get => _releases.Delay;
        set => _releases.Delay = value;
    }

    /// <summary>
    ///     Gets or sets the failure of the update.
    /// </summary>
    public UpdateErrorOption Error
    {
        get => _releases.Error;
        set => _releases.Error = value;
    }

    /// <summary>
    ///     Closes Revit, installs a requested update, and opens the next Revit.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the next Revit version.</param>
    /// <remarks>If <see cref="Delay" /> isn't zero, the next Revit opens during the installation.</remarks>
    public void Restart(int revitVersion)
    {
        var isInstalling = CloseRevit();
        StopService();

        if (revitVersion != _revitVersion)
        {
            _revitVersion = revitVersion;
            _releases = new EmulatedReleases(revitVersion, _timeProvider) { HasNewVersion = _releases.HasNewVersion, Delay = _releases.Delay, Error = _releases.Error };
            isInstalling = false;
        }

        _relay = new UpdateRelay(ConnectionTimeout, _timeProvider);

        if (isInstalling && Delay > TimeSpan.Zero)
        {
            _relay.ReportInstallation();
            _ = StartServiceAsync(_relay, Delay);
        }
        else
        {
            StartService();
        }
    }

    /// <inheritdoc />
    bool ISignatureVerifier.IsSignedByPublisher(string path)
    {
        return Error is not UpdateErrorOption.OtherPublisher;
    }

    /// <inheritdoc />
    Task IRevitProcesses.WaitForExitAsync(CancellationToken cancellationToken)
    {
        return _exit.Task.WaitAsync(cancellationToken);
    }

    /// <inheritdoc />
    void IUpdater.Start(string packagePath, string sha256)
    {
        switch (Error)
        {
            case UpdateErrorOption.AdministratorRights:
                CreateStore().WriteResult(new InstallationResult { ExitCode = UserExitErrorCode, IsDeclined = true });
                break;
            case UpdateErrorOption.Installation:
                CreateStore().WriteResult(new InstallationResult { ExitCode = InstallationErrorCode });
                break;
            default:
                _installedVersions[_revitVersion] = _releases.NewVersion;
                CreateStore().WriteResult(new InstallationResult { ExitCode = 0 });
                break;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        StopService();

        if (_folder.IsValueCreated)
        {
            _folder.Value.Delete(recursive: true);
        }
    }

    private bool CloseRevit()
    {
        if (_service is not { } service)
        {
            return false;
        }

        var ended = new TaskCompletionSource();
        service.StateChanged += OnServiceStateChanged;
        using var registration = service.InstallationStarted.Register(() => ended.TrySetResult());

        // The service waits only for the end of Revit after a person requests the installation
        if (service.GetStateAsync(CancellationToken.None).Result.Stage is UpdateStage.Waiting)
        {
            _exit.SetResult();
            ended.Task.Wait();
        }

        service.StateChanged -= OnServiceStateChanged;
        _exit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        return service.InstallationStarted.IsCancellationRequested;

        void OnServiceStateChanged(object? sender, UpdateState eventArgs)
        {
            if (eventArgs.Stage is not (UpdateStage.Waiting or UpdateStage.Installing))
            {
                ended.TrySetResult();
            }
        }
    }

    private void StartService()
    {
        _service = new UpdateService(new InstalledProduct(GetInstalledVersion(), InstallationKind), CreateStore(), _releases, this, this, this, _timeProvider, _logger);
        _service.Start();
        _relay.Connect(_service);
        _service.CheckAsync(CancellationToken.None);
    }

    private async Task StartServiceAsync(UpdateRelay relay, TimeSpan delay)
    {
        await Task.Delay(delay, _timeProvider);

        // A later restart replaced the Revit that waited for the installation
        if (relay == _relay && _service is null)
        {
            StartService();
        }
    }

    private void StopService()
    {
        if (_service is null)
        {
            return;
        }

        _relay.Disconnect(_service);
        _service.StopAsync().Wait();
        _service = null;
    }

    private ReleaseVersion GetInstalledVersion()
    {
        return _installedVersions.GetValueOrDefault(_revitVersion, _releases.FirstVersion);
    }

    private UpdateStore CreateStore()
    {
        return new UpdateStore(Path.Combine(_folder.Value.FullName, $"{_revitVersion}-{InstallationKind}"), _logger);
    }
}

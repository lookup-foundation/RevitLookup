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
using RevitLookup.Playground.GitHub.Releases;

namespace RevitLookup.Playground.Revit.Updates;

/// <summary>
///     Represents the installed RevitLookup with its background process and its updater.
/// </summary>
/// <remarks>The service of the update is the one of the product. The class replaces the installed files, the verification of the signature, the end of Revit, and Windows Installer.</remarks>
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

    /// <summary>
    ///     The time to wait for the background process, which is the one of <c>SessionRegistration</c>.
    /// </summary>
    public static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(15);

    private readonly CancellationTokenSource _disposal = new();
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Playground.Revit.");
    private readonly Dictionary<int, Task> _installations = [];
    private readonly Dictionary<int, InstalledProduct> _installedProducts = [];
    private readonly ILogger _logger;
    private readonly IReleaseSource _releases;
    private readonly TimeProvider _timeProvider;
    private TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private string? _packagePath;
    private UpdateRelay _relay;
    private int _revitVersion;
    private UpdateService? _service;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedUpdates" /> class.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <param name="releases">The releases on the server.</param>
    /// <param name="timeProvider">The clock of the installation and the timeouts.</param>
    /// <param name="logger">The logger of the failures.</param>
    public EmulatedUpdates(int revitVersion, IReleaseSource releases, TimeProvider timeProvider, ILogger logger)
    {
        _revitVersion = revitVersion;
        _releases = releases;
        _timeProvider = timeProvider;
        _logger = logger;
        _relay = new UpdateRelay(ConnectionTimeout, timeProvider);
        LoadedVersion = InstalledProduct.Version;

        StartService();
    }

    /// <summary>
    ///     An event that is raised when <see cref="InstalledProduct" /> changes.
    /// </summary>
    public event EventHandler? InstalledProductChanged;

    /// <summary>
    ///     Gets the implementation of the contract for the open Revit.
    /// </summary>
    public IUpdates Contract => _relay;

    /// <summary>
    ///     Gets the version that the open Revit loaded at its start.
    /// </summary>
    public ReleaseVersion LoadedVersion { get; private set; }

    /// <summary>
    ///     Gets or sets the installed files for the current version of Revit.
    /// </summary>
    /// <remarks>The next Revit loads a changed version, as after an installation by hand.</remarks>
    public InstalledProduct InstalledProduct
    {
        get => GetInstalledProduct(_revitVersion);
        set => ChangeInstalledProduct(_revitVersion, value);
    }

    /// <summary>
    ///     Gets or sets the time of an installation.
    /// </summary>
    public TimeSpan InstallationTime { get; set; }

    /// <summary>
    ///     Gets or sets the failure of the next installation.
    /// </summary>
    public InstallationError InstallationError { get; set; }

    /// <summary>
    ///     Closes Revit, installs a requested update, and opens the next Revit.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the next Revit version.</param>
    /// <remarks>If <see cref="InstallationTime" /> isn't zero, the next Revit opens during the installation and loads the previous version.</remarks>
    public void Restart(int revitVersion)
    {
        var isInstallationStarted = CloseRevit();
        StopService();

        if (isInstallationStarted)
        {
            _installations[_revitVersion] = InstallAsync(_revitVersion, _packagePath!);
        }

        _revitVersion = revitVersion;
        _relay = new UpdateRelay(ConnectionTimeout, _timeProvider);
        LoadedVersion = InstalledProduct.Version;

        _ = StartServiceAfterInstallationAsync(_relay);
    }

    /// <summary>
    ///     Deletes the stored releases and the downloaded installer and starts the background process again.
    /// </summary>
    /// <remarks>The next search is the one of the first start on a new computer.</remarks>
    public void ClearCache()
    {
        var isRunning = _service is not null;
        StopService();

        if (Directory.Exists(CreateStore(_revitVersion).Folder))
        {
            Directory.Delete(CreateStore(_revitVersion).Folder, recursive: true);
        }

        if (isRunning)
        {
            StartService();
        }
    }

    /// <inheritdoc />
    bool ISignatureVerifier.IsSignedByPublisher(string path)
    {
        return InstallationError is not InstallationError.OtherPublisher;
    }

    /// <inheritdoc />
    Task IRevitProcesses.WaitForExitAsync(CancellationToken cancellationToken)
    {
        return _exit.Task.WaitAsync(cancellationToken);
    }

    /// <inheritdoc />
    void IUpdater.Start(string packagePath, string sha256)
    {
        _packagePath = packagePath;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _disposal.Cancel();
        _disposal.Dispose();
        StopService();
        _folder.Delete(recursive: true);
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

    private async Task InstallAsync(int revitVersion, string packagePath)
    {
        await Task.Delay(InstallationTime, _timeProvider, _disposal.Token);

        switch (InstallationError)
        {
            case InstallationError.AdministratorRights:
                CreateStore(revitVersion).WriteResult(new InstallationResult { ExitCode = UserExitErrorCode, IsDeclined = true });
                break;
            case InstallationError.WindowsInstaller:
                CreateStore(revitVersion).WriteResult(new InstallationResult { ExitCode = InstallationErrorCode });
                break;
            default:
                // The content of an emulated installer is zeros, therefore the version comes from its name
                ReleaseVersion.TryParse(Path.GetFileName(packagePath).Split('-')[1], out var version);
                ChangeInstalledProduct(revitVersion, GetInstalledProduct(revitVersion) with { Version = version });
                CreateStore(revitVersion).WriteResult(new InstallationResult { ExitCode = 0 });
                break;
        }
    }

    private async Task StartServiceAfterInstallationAsync(UpdateRelay relay)
    {
        if (_installations.TryGetValue(_revitVersion, out var installation) && !installation.IsCompleted)
        {
            relay.ReportInstallation();
            await installation;
        }

        // A later restart replaced the Revit that waited for the installation
        if (relay == _relay)
        {
            StartService();
        }
    }

    // The product does the same at the start of the background process and at the registration of the first Revit
    private void StartService()
    {
        _service = new UpdateService(InstalledProduct, CreateStore(_revitVersion), _releases, this, this, this, _timeProvider, _logger);
        _service.Start();
        _relay.Connect(_service);
        _service.CheckAsync(CancellationToken.None);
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

    private InstalledProduct GetInstalledProduct(int revitVersion)
    {
        return _installedProducts.GetValueOrDefault(revitVersion, new InstalledProduct(ReleaseCatalog.FirstVersion, InstallationKind.SingleUser));
    }

    private void ChangeInstalledProduct(int revitVersion, InstalledProduct product)
    {
        _installedProducts[revitVersion] = product;
        InstalledProductChanged?.Invoke(this, EventArgs.Empty);
    }

    private UpdateStore CreateStore(int revitVersion)
    {
        return new UpdateStore(Path.Combine(_folder.FullName, $"{revitVersion}"), _logger);
    }
}

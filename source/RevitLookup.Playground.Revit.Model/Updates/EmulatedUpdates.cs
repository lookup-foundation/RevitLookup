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
using RevitLookup.Ipc.Updates;
using RevitLookup.Updates;
using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Releases;
using RevitLookup.Updates.Signatures;

namespace RevitLookup.Playground.Revit.Model.Updates;

/// <summary>
///     Represents the installed RevitLookup with its background process and its updater.
/// </summary>
/// <remarks>The service of the update is the one of the product. The class replaces the installed files, the verification of the signature, the end of Revit, and Windows Installer.</remarks>
public sealed partial class EmulatedUpdates : ISignatureVerifier, IRevitProcesses, IUpdater, IAsyncDisposable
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
    ///     The time to wait for the background process, which is the one of <c>SessionRegistryConnection</c>.
    /// </summary>
    public static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(15);

    private readonly SemaphoreSlim _access = new(initialCount: 1);
    private readonly CancellationTokenSource _disposal = new();
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Playground.Revit.");
    private readonly Dictionary<int, Task> _installations = [];
    private readonly Dictionary<int, InstalledProduct> _installedProducts = [];
    private readonly ReleaseVersion _firstVersion;
    private readonly ILogger _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly IReleaseSource _releases;
    private readonly TimeProvider _timeProvider;
    private TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private Task _firstCheck = Task.CompletedTask;
    private string? _packagePath;
    private UpdatesProxy _proxy;
    private int _revitVersion;
    private UpdateService? _service;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedUpdates" /> class.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <param name="firstVersion">The version of RevitLookup that each version of Revit has at first.</param>
    /// <param name="releases">The releases on the server.</param>
    /// <param name="timeProvider">The clock of the installation and the timeouts.</param>
    /// <param name="loggerFactory">The factory of the loggers.</param>
    public EmulatedUpdates(int revitVersion, ReleaseVersion firstVersion, IReleaseSource releases, TimeProvider timeProvider, ILoggerFactory loggerFactory)
    {
        _revitVersion = revitVersion;
        _firstVersion = firstVersion;
        _releases = releases;
        _timeProvider = timeProvider;
        _loggerFactory = loggerFactory;
        _logger = loggerFactory.CreateLogger<EmulatedUpdates>();
        _proxy = new UpdatesProxy(ConnectionTimeout, timeProvider);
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
    public IUpdates Contract => _proxy;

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
    /// <returns>A task that represents the asynchronous restart.</returns>
    /// <remarks>If <see cref="InstallationTime" /> isn't zero, the next Revit opens during the installation and loads the previous version.</remarks>
    public async Task RestartAsync(int revitVersion)
    {
        await _access.WaitAsync();

        try
        {
            var isInstallationStarted = await CloseRevitAsync();
            await StopServiceAsync();

            if (isInstallationStarted)
            {
                StartInstallation(_revitVersion, _packagePath!);
            }

            _revitVersion = revitVersion;
            _proxy = new UpdatesProxy(ConnectionTimeout, _timeProvider);
            LoadedVersion = InstalledProduct.Version;

            if (_installations.TryGetValue(revitVersion, out var installation) && !installation.IsCompleted)
            {
                _proxy.ReportInstallation();
            }
            else
            {
                StartService();
            }
        }
        finally
        {
            _access.Release();
        }
    }

    /// <summary>
    ///     Deletes the stored releases and the downloaded installer and starts the background process again.
    /// </summary>
    /// <returns>A task that represents the asynchronous operation.</returns>
    /// <remarks>The next search is the one of the first start on a new computer.</remarks>
    public async Task ClearCacheAsync()
    {
        await _access.WaitAsync();

        try
        {
            var isRunning = _service is not null;
            await StopServiceAsync();

            if (Directory.Exists(CreateStore(_revitVersion).Folder))
            {
                Directory.Delete(CreateStore(_revitVersion).Folder, recursive: true);
            }

            if (isRunning)
            {
                StartService();
            }
        }
        finally
        {
            _access.Release();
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
    public async ValueTask DisposeAsync()
    {
        await _disposal.CancelAsync();
        _disposal.Dispose();
        await StopServiceAsync();
        _folder.Delete(recursive: true);
    }

    private async Task<bool> CloseRevitAsync()
    {
        if (_service is not { } service)
        {
            return false;
        }

        var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        service.StateChanged += OnServiceStateChanged;
        await using var registration = service.InstallationStarted.Register(() => ended.TrySetResult());

        var state = await service.GetStateAsync(CancellationToken.None);
        if (state.Stage is UpdateStage.Waiting)
        {
            _exit.SetResult();
            await ended.Task;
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

    private void StartInstallation(int revitVersion, string packagePath)
    {
        if (InstallationTime > TimeSpan.Zero)
        {
            _installations[revitVersion] = InstallAfterDelayAsync(revitVersion, packagePath, _disposal.Token);
        }
        else
        {
            Install(revitVersion, packagePath);
        }
    }

    private async Task InstallAfterDelayAsync(int revitVersion, string packagePath, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(InstallationTime, _timeProvider, cancellationToken);
            await _access.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The emulator closed during the installation
            return;
        }

        try
        {
            Install(revitVersion, packagePath);

            if (_service is null && _revitVersion == revitVersion)
            {
                StartService();
            }
        }
        catch (Exception exception)
        {
            LogInstallationFailed(exception);
        }
        finally
        {
            _access.Release();
        }
    }

    private void Install(int revitVersion, string packagePath)
    {
        switch (InstallationError)
        {
            case InstallationError.AdministratorRights:
                CreateStore(revitVersion).WriteResult(new InstallationResult { ExitCode = UserExitErrorCode, IsDeclined = true });
                break;
            case InstallationError.WindowsInstaller:
                CreateStore(revitVersion).WriteResult(new InstallationResult { ExitCode = InstallationErrorCode });
                break;
            default:
                ReleaseVersion.TryParse(Path.GetFileName(packagePath).Split('-')[1], out var version);
                ChangeInstalledProduct(revitVersion, GetInstalledProduct(revitVersion) with { Version = version });
                CreateStore(revitVersion).WriteResult(new InstallationResult { ExitCode = 0 });
                break;
        }
    }

    private void StartService()
    {
        _service = new UpdateService(InstalledProduct, CreateStore(_revitVersion), _releases, this, this, this, _timeProvider, _loggerFactory.CreateLogger<UpdateService>());
        _service.Start();
        _proxy.Connect(_service);
        _firstCheck = _service.CheckAsync(CancellationToken.None);
    }

    private async Task StopServiceAsync()
    {
        if (_service is not { } service)
        {
            return;
        }

        _proxy.Disconnect(service);
        await _firstCheck;
        await service.StopAsync();
        _service = null;
    }

    private InstalledProduct GetInstalledProduct(int revitVersion)
    {
        return _installedProducts.GetValueOrDefault(revitVersion, new InstalledProduct(_firstVersion, InstallationKind.SingleUser));
    }

    private void ChangeInstalledProduct(int revitVersion, InstalledProduct product)
    {
        _installedProducts[revitVersion] = product;
        InstalledProductChanged?.Invoke(this, EventArgs.Empty);
    }

    private UpdateStore CreateStore(int revitVersion)
    {
        return new UpdateStore(Path.Combine(_folder.FullName, $"{revitVersion}"), _loggerFactory.CreateLogger<UpdateStore>());
    }

    [LoggerMessage(LogLevel.Error, "Emulated installation of the update failed")]
    private partial void LogInstallationFailed(Exception exception);
}

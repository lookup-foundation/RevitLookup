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

using System.ComponentModel;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Updates;
using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Releases;
using RevitLookup.Updates.Signatures;

namespace RevitLookup.Updates;

/// <summary>
///     Finds, downloads, and installs the update for one version of Revit.
/// </summary>
/// <param name="product">The installed RevitLookup.</param>
/// <param name="store">The folder with the installer and the state.</param>
/// <param name="releases">The source of the releases.</param>
/// <param name="signatures">The verifier of the publisher.</param>
/// <param name="processes">The open Revit processes.</param>
/// <param name="updater">The program that installs the update.</param>
/// <param name="timeProvider">The clock of the timeouts.</param>
/// <param name="logger">The logger of the failures.</param>
/// <remarks>All windows of one Revit version share the service. It runs one operation at a time and ignores a command that the current stage doesn't permit.</remarks>
public sealed partial class UpdateService(InstalledProduct product, UpdateStore store, IReleaseSource releases, ISignatureVerifier signatures, IRevitProcesses processes, IUpdater updater, TimeProvider timeProvider, ILogger<UpdateService> logger) : IUpdates
{
    /// <summary>
    ///     The number of failed installations of a release after which the service offers only the link to the installer.
    /// </summary>
    public const int FailureLimit = 3;

    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(30);

    private readonly CancellationTokenSource _installationStarted = new();
    private readonly Lock _lock = new();
    private Task _completion = Task.CompletedTask;
    private bool _isStopped;
    private CancellationTokenSource? _operation;
    private UpdateRecord _record = new();
    private UpdateState _state = new() { Stage = UpdateStage.Checking };

    /// <inheritdoc />
    /// <remarks>The handlers run in the order of the states and must return without a wait.</remarks>
    public event EventHandler<UpdateState>? StateChanged;

    /// <summary>
    ///     Gets the token that is canceled after the start of the updater.
    /// </summary>
    /// <remarks>The process then ends, because the updater replaces its files.</remarks>
    public CancellationToken InstallationStarted => _installationStarted.Token;

    /// <summary>
    ///     Gets a value indicating whether the service downloads an update, waits for the end of Revit, or installs the update.
    /// </summary>
    public bool IsActive
    {
        get
        {
            lock (_lock)
            {
                return _state.Stage is UpdateStage.Downloading or UpdateStage.Waiting or UpdateStage.Installing;
            }
        }
    }

    /// <summary>
    ///     Reads the result of the last installation and continues a requested installation.
    /// </summary>
    public void Start()
    {
        lock (_lock)
        {
            _record = store.ReadRecord();

            var record = ApplyResult(_record, store.TakeResult());
            if (record != _record)
            {
                SaveRecord(record);
            }

            _state = CreateState(UpdateStage.Checking);
        }

        Run(UpdateStep.Installation, () => _record is { IsInstallationRequested: true, File: not null } ? CreateState(UpdateStage.Waiting) : null, InstallAfterExitAsync);
    }

    /// <summary>
    ///     Ends the current operation.
    /// </summary>
    /// <returns>A task that represents the asynchronous end of the operation.</returns>
    /// <remarks>The next service for the same folder continues a requested installation.</remarks>
    public Task StopAsync()
    {
        lock (_lock)
        {
            _isStopped = true;
            _operation?.Cancel();

            return _completion;
        }
    }

    /// <inheritdoc />
    public Task<UpdateState> GetStateAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return Task.FromResult(_state);
        }
    }

    /// <inheritdoc />
    public Task CheckAsync(CancellationToken cancellationToken)
    {
        Run(UpdateStep.Check, () => _state.Stage is UpdateStage.Installing ? null : CreateState(UpdateStage.Checking), FindUpdateAsync);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DownloadAsync(CancellationToken cancellationToken)
    {
        Run(UpdateStep.Download, () => _record.File is not null && _state is { Stage: UpdateStage.Available } or { Failure.Step: UpdateStep.Download } ? CreateState(UpdateStage.Downloading) with { DownloadedBytes = 0 } : null, DownloadPackageAsync);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task InstallAsync(CancellationToken cancellationToken)
    {
        Run(UpdateStep.Installation, () =>
        {
            if (_state is not ({ Stage: UpdateStage.Ready } or { Failure: { Step: UpdateStep.Installation, CanRetry: true } }))
            {
                return null;
            }

            SaveRecord(_record with { IsInstallationRequested = true });

            return CreateState(UpdateStage.Waiting);
        }, InstallAfterExitAsync);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task CancelAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (_state.Stage is UpdateStage.Downloading or UpdateStage.Waiting)
            {
                _operation?.Cancel();
            }
        }

        return Task.CompletedTask;
    }

    private UpdateRecord ApplyResult(UpdateRecord record, InstallationResult? result)
    {
        if (record is not { Releases: [{ Version: { } version }, ..], File: not null })
        {
            return record;
        }

        if (result is { ExitCode: 0 } || ReleaseVersion.TryParse(version, out var releaseVersion) && releaseVersion.CompareTo(product.Version) <= 0)
        {
            LogInstalled(version);
            store.DeletePackages();

            return new UpdateRecord { Releases = record.Releases, CheckedAt = record.CheckedAt };
        }

        if (!record.IsInstallationStarted)
        {
            return record;
        }

        if (result is { IsPostponed: true })
        {
            LogPostponed(version);

            return record with { IsInstallationStarted = false };
        }

        return result is { IsDeclined: true }
            ? AddFailure(record, UpdateFailureCause.AdministratorRights, code: null)
            : AddFailure(record, UpdateFailureCause.Installer, result?.ExitCode);
    }

    private async Task<UpdateState> FindUpdateAsync(CancellationToken cancellationToken)
    {
        AvailableUpdate? update;

        try
        {
            using var timeout = new CancellationTokenSource(CheckTimeout, timeProvider);
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellationToken);
            update = await ReleaseSelection.FindLatestAsync(releases, product, cancellation.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return CreateState(UpdateStage.Checking);
        }
        catch (Exception exception)
        {
            LogStepFailed(UpdateStep.Check, exception);

            return await HasPackageAsync().ConfigureAwait(false) ? CreateReadyState() : CreateFailedState(UpdateStep.Check, exception);
        }

        var checkedAt = timeProvider.GetUtcNow();

        if (update is null || update.Version.CompareTo(product.Version) <= 0)
        {
            store.DeletePackages();
            SaveRecord(new UpdateRecord { Releases = update?.Releases, CheckedAt = checkedAt });

            return CreateState(UpdateStage.Latest);
        }

        if (_record.File != update.File)
        {
            store.DeletePackages();
            SaveRecord(new UpdateRecord());
        }

        SaveRecord(_record with { Releases = update.Releases, File = update.File, CheckedAt = checkedAt });

        return _record.Failure is not null || await HasPackageAsync().ConfigureAwait(false) ? CreateReadyState() : CreateState(UpdateStage.Available);
    }

    private async Task<UpdateState> DownloadPackageAsync(CancellationToken cancellationToken)
    {
        var file = _record.File!;
        var path = store.GetPackagePath(file);

        using var timeout = new CancellationTokenSource(DownloadTimeout, timeProvider);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token, cancellationToken);

        try
        {
            if (!await UpdatePackage.MatchesAsync(path, file, cancellation.Token).ConfigureAwait(false))
            {
                Directory.CreateDirectory(store.Folder);

                var source = await releases.OpenAsync(file, cancellation.Token).ConfigureAwait(false);
                await using (source.ConfigureAwait(false))
                {
                    await UpdatePackage.DownloadAsync(source, file, path, ReportDownload, cancellation.Token).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return CreateState(UpdateStage.Available);
        }
        catch (Exception exception)
        {
            LogStepFailed(UpdateStep.Download, exception);

            return CreateFailedState(UpdateStep.Download, exception);
        }

        if (!signatures.IsSignedByPublisher(path))
        {
            store.DeletePackages();

            return CreateFailedState(UpdateStep.Download, UpdateFailureCause.Signature);
        }

        LogDownloaded(file.Name);

        return CreateReadyState();
    }

    private async Task<UpdateState> InstallAfterExitAsync(CancellationToken cancellationToken)
    {
        var file = _record.File!;

        try
        {
            if (await FindPackageFailureAsync(file, cancellationToken).ConfigureAwait(false) is { } failureBefore)
            {
                return failureBefore;
            }

            await processes.WaitForExitAsync(cancellationToken).ConfigureAwait(false);

            // Another program can change the file during the wait
            if (await FindPackageFailureAsync(file, cancellationToken).ConfigureAwait(false) is { } failureAfter)
            {
                return failureAfter;
            }
        }
        catch (OperationCanceledException)
        {
            return CancelInstallation();
        }
        catch (Exception exception)
        {
            LogStepFailed(UpdateStep.Installation, exception);
            SaveRecord(AddFailure(_record, UpdateFailureCause.Installer, code: null));

            return CreateReadyState();
        }

        lock (_lock)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return CancelInstallation();
            }

            SaveRecord(_record with { IsInstallationStarted = true });
            SetState(CreateState(UpdateStage.Installing));
        }

        try
        {
            updater.Start(store.GetPackagePath(file), file.Sha256!);
        }
        catch (Exception exception) when (exception is Win32Exception or IOException or UnauthorizedAccessException)
        {
            LogStepFailed(UpdateStep.Installation, exception);
            SaveRecord(AddFailure(_record, UpdateFailureCause.Installer, code: null));

            return CreateReadyState();
        }

        LogInstallationStarted(file.Name);
        await _installationStarted.CancelAsync().ConfigureAwait(false);

        return CreateState(UpdateStage.Installing);
    }

    private UpdateState CancelInstallation()
    {
        if (!_isStopped)
        {
            SaveRecord(_record with { IsInstallationRequested = false });
        }

        return CreateReadyState();
    }

    private async Task<UpdateState?> FindPackageFailureAsync(PublishedFile file, CancellationToken cancellationToken)
    {
        var path = store.GetPackagePath(file);

        UpdateFailureCause cause;
        if (!await UpdatePackage.MatchesAsync(path, file, cancellationToken).ConfigureAwait(false))
        {
            cause = UpdateFailureCause.DamagedFile;
        }
        else if (!signatures.IsSignedByPublisher(path))
        {
            cause = UpdateFailureCause.Signature;
        }
        else
        {
            return null;
        }

        store.DeletePackages();
        SaveRecord(_record with { IsInstallationRequested = false });

        return CreateFailedState(UpdateStep.Download, cause);
    }

    private async Task<bool> HasPackageAsync()
    {
        return _record.File is { } file && await UpdatePackage.MatchesAsync(store.GetPackagePath(file), file, CancellationToken.None).ConfigureAwait(false);
    }

    /// <summary>
    ///     Starts an operation if no other one runs.
    /// </summary>
    /// <param name="step">The step that the operation completes.</param>
    /// <param name="createFirstState">The function that creates the state during the operation, or returns <see langword="null" /> if the current state doesn't permit the operation.</param>
    /// <param name="operation">The operation, which returns the state after its end.</param>
    private void Run(UpdateStep step, Func<UpdateState?> createFirstState, Func<CancellationToken, Task<UpdateState>> operation)
    {
        lock (_lock)
        {
            if (_isStopped || _operation is not null || createFirstState() is not { } firstState)
            {
                return;
            }

            _operation = new CancellationTokenSource();
            SetState(firstState);

            var cancellationToken = _operation.Token;
            _completion = Task.Run(() => CompleteAsync(step, operation, cancellationToken), CancellationToken.None);
        }
    }

    private async Task CompleteAsync(UpdateStep step, Func<CancellationToken, Task<UpdateState>> operation, CancellationToken cancellationToken)
    {
        UpdateState state;

        try
        {
            state = await operation(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            LogStepFailed(step, exception);
            state = CreateFailedState(step, exception);
        }

        lock (_lock)
        {
            _operation = null;
            SetState(state);
        }
    }

    private void ReportDownload(long size)
    {
        lock (_lock)
        {
            SetState(_state with { DownloadedBytes = size });
        }
    }

    private void SetState(UpdateState state)
    {
        if (_state != state)
        {
            _state = state;
            StateChanged?.Invoke(this, state);
        }
    }

    private void SaveRecord(UpdateRecord record)
    {
        _record = record;
        store.WriteRecord(record);
    }

    private UpdateState CreateState(UpdateStage stage)
    {
        return new UpdateState { Stage = stage, Releases = _record.Releases, CheckedAt = _record.CheckedAt };
    }

    private UpdateState CreateReadyState()
    {
        return _record.Failure is { } failure ? CreateState(UpdateStage.Failed) with { Failure = failure } : CreateState(UpdateStage.Ready);
    }

    private UpdateState CreateFailedState(UpdateStep step, UpdateFailureCause cause, int? code = null)
    {
        return CreateState(UpdateStage.Failed) with { Failure = new UpdateFailure { Step = step, Cause = cause, Code = code, CanRetry = true } };
    }

    private UpdateState CreateFailedState(UpdateStep step, Exception exception)
    {
        return exception switch
        {
            HttpRequestException { StatusCode: HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests } => CreateFailedState(step, UpdateFailureCause.RequestLimit),
            HttpRequestException { StatusCode: { } statusCode } => CreateFailedState(step, UpdateFailureCause.Server, (int)statusCode),
            HttpRequestException or OperationCanceledException => CreateFailedState(step, UpdateFailureCause.Connection),
            JsonException => CreateFailedState(step, UpdateFailureCause.Server),
            InvalidDataException => CreateFailedState(step, UpdateFailureCause.DamagedFile),
            _ => CreateFailedState(step, UpdateFailureCause.Storage)
        };
    }

    private static UpdateRecord AddFailure(UpdateRecord record, UpdateFailureCause cause, int? code)
    {
        var failureCount = record.FailureCount + 1;

        return record with
        {
            IsInstallationRequested = false,
            IsInstallationStarted = false,
            FailureCount = failureCount,
            Failure = new UpdateFailure { Step = UpdateStep.Installation, Cause = cause, Code = code, CanRetry = failureCount < FailureLimit }
        };
    }

    [LoggerMessage(LogLevel.Warning, "Step {Step} of the update failed; the state of the update contains the cause")]
    private partial void LogStepFailed(UpdateStep step, Exception exception);

    [LoggerMessage(LogLevel.Information, "The installer {FileName} is downloaded and verified")]
    private partial void LogDownloaded(string fileName);

    [LoggerMessage(LogLevel.Information, "The updater of {FileName} is started")]
    private partial void LogInstallationStarted(string fileName);

    [LoggerMessage(LogLevel.Information, "The update {Version} is installed")]
    private partial void LogInstalled(string version);

    [LoggerMessage(LogLevel.Information, "The installation of {Version} waits for the next end of Revit")]
    private partial void LogPostponed(string version);
}

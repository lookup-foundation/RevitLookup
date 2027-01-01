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

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Updates;
using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Releases;
using RevitLookup.Updates.Signatures;

namespace RevitLookup.Updates.Tests;

/// <summary>
///     Runs the update of an installed RevitLookup 2027.0.4 in a temporary folder.
/// </summary>
/// <remarks>The object replaces the signature check, the open Revit processes, and the updater.</remarks>
internal sealed class TestUpdate : ISignatureVerifier, IRevitProcesses, IUpdater, IAsyncDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"RevitLookup.Tests.{Guid.NewGuid():N}");
    private readonly ConcurrentQueue<(string PackagePath, string Sha256)> _startedInstallations = new();
    private TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TaskCompletionSource _wait = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    ///     Initializes a new instance of the <see cref="TestUpdate" /> class.
    /// </summary>
    public TestUpdate()
    {
        Store = new UpdateStore(_folder, NullLogger.Instance);
        Releases = new FakeReleaseSource { Pages = [[FakeReleaseSource.CreateRelease("2027.1.0", PackageName)]] };
        Service = CreateService();
    }

    /// <summary>
    ///     The name of the published installer.
    /// </summary>
    public const string PackageName = "RevitLookup-2027.1.0-SingleUser.msi";

    /// <summary>
    ///     Gets the folder of the update.
    /// </summary>
    public UpdateStore Store { get; }

    /// <summary>
    ///     Gets the published releases.
    /// </summary>
    public FakeReleaseSource Releases { get; }

    /// <summary>
    ///     Gets the log of the service.
    /// </summary>
    public FakeLogger<UpdateService> Logger { get; } = new();

    /// <summary>
    ///     Gets the clock of the timeouts.
    /// </summary>
    public FakeTimeProvider TimeProvider { get; } = new();

    /// <summary>
    ///     Gets the service of the current background process.
    /// </summary>
    public UpdateService Service { get; private set; }

    /// <summary>
    ///     Gets the path of the downloaded installer.
    /// </summary>
    public string PackagePath => Path.Combine(_folder, PackageName);

    /// <summary>
    ///     Gets or sets the installed version.
    /// </summary>
    public ReleaseVersion InstalledVersion { get; set; } = new(2027, 0, 4, IsPreview: false);

    /// <summary>
    ///     Gets or sets a value indicating whether the publisher of RevitLookup signed the installer.
    /// </summary>
    public bool IsSigned { get; set; } = true;

    /// <summary>
    ///     Gets or sets the exception of the signature check, or <see langword="null" /> for a complete check.
    /// </summary>
    public Exception? SignatureFailure { get; set; }

    /// <summary>
    ///     Gets or sets the exception of the start of the updater, or <see langword="null" /> for a successful start.
    /// </summary>
    public Exception? StartFailure { get; set; }

    /// <summary>
    ///     Gets the installers that the updater received.
    /// </summary>
    public IReadOnlyCollection<(string PackagePath, string Sha256)> StartedInstallations => _startedInstallations;

    /// <summary>
    ///     Gets the names of the files in the folder of the update.
    /// </summary>
    public IEnumerable<string> FileNames => Directory.Exists(_folder) ? new DirectoryInfo(_folder).GetFiles().Select(static file => file.Name) : [];

    /// <summary>
    ///     Ends the background process and starts the next one.
    /// </summary>
    /// <returns>A task that represents the asynchronous restart.</returns>
    public async Task RestartAsync()
    {
        await Service.StopAsync();
        _exit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _wait = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Service = CreateService();
        Service.Start();
    }

    /// <summary>
    ///     Closes the last Revit.
    /// </summary>
    public void CloseRevit()
    {
        _exit.TrySetResult();
    }

    /// <summary>
    ///     Downloads the installer.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous download.</returns>
    public async Task DownloadAsync(CancellationToken cancellationToken)
    {
        await RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);
        await RunAsync(service => service.DownloadAsync(cancellationToken), UpdateStage.Ready, cancellationToken);
    }

    /// <summary>
    ///     Requests the installation while Revit is open.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous request.</returns>
    /// <remarks>The task completes after the first check of the installer, when the service waits for the end of Revit.</remarks>
    public async Task RequestInstallationAsync(CancellationToken cancellationToken)
    {
        await RunAsync(service => service.InstallAsync(cancellationToken), UpdateStage.Waiting, cancellationToken);
        await _wait.Task.WaitAsync(cancellationToken);
    }

    /// <summary>
    ///     Runs a command and waits for a stage.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <param name="stage">The expected stage after the command.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous command.
    ///     The task result contains the state with the expected stage.
    /// </returns>
    public async Task<UpdateState> RunAsync(Func<IUpdates, Task> command, UpdateStage stage, CancellationToken cancellationToken)
    {
        var reached = new TaskCompletionSource<UpdateState>(TaskCreationOptions.RunContinuationsAsynchronously);
        Service.StateChanged += OnStateChanged;

        try
        {
            await command(Service);

            return await reached.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            Service.StateChanged -= OnStateChanged;
        }

        void OnStateChanged(object? sender, UpdateState state)
        {
            if (state.Stage == stage)
            {
                reached.TrySetResult(state);
            }
        }
    }

    /// <inheritdoc />
    public bool IsSignedByPublisher(string path)
    {
        return SignatureFailure is null ? IsSigned : throw SignatureFailure;
    }

    /// <inheritdoc />
    public Task WaitForExitAsync(CancellationToken cancellationToken)
    {
        _wait.TrySetResult();

        return _exit.Task.WaitAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Start(string packagePath, string sha256)
    {
        if (StartFailure is not null)
        {
            throw StartFailure;
        }

        _startedInstallations.Enqueue((packagePath, sha256));
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await Service.StopAsync();

        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private UpdateService CreateService()
    {
        return new UpdateService(new InstalledProduct(InstalledVersion, InstallationKind.SingleUser), Store, Releases, this, this, this, TimeProvider, Logger);
    }
}

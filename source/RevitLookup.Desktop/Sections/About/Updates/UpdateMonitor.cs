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

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Updates;

namespace RevitLookup.Desktop.Sections.About.Updates;

/// <summary>
///     Represents the update of RevitLookup for all windows of the process.
/// </summary>
/// <param name="updates">The contract of the add-in.</param>
/// <param name="synchronizationContext">The user interface thread, which receives the state from the thread of the connection.</param>
/// <param name="logger">The logger of the failed requests.</param>
/// <remarks>The state changes on the user interface thread.</remarks>
internal sealed partial class UpdateMonitor(IUpdates updates, SynchronizationContext synchronizationContext, ILogger<UpdateMonitor> logger) : BackgroundService
{
    private bool _hasState;

    /// <summary>
    ///     An event that is raised when <see cref="State" /> changes.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    ///     Gets the state of the update.
    /// </summary>
    public UpdateState State { get; private set; } = new() { Stage = UpdateStage.Checking };

    /// <summary>
    ///     Gets the release that waits for a decision of a person, or <see langword="null" /> if there is none.
    /// </summary>
    /// <remarks>A repeated search preserves the release until its end.</remarks>
    public UpdateRelease? AvailableRelease { get; private set; }

    /// <inheritdoc />
    public override Task StartAsync(CancellationToken cancellationToken)
    {
        updates.StateChanged += OnUpdatesStateChanged;

        return base.StartAsync(cancellationToken);
    }

    /// <inheritdoc />
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);

        updates.StateChanged -= OnUpdatesStateChanged;
    }

    /// <summary>
    ///     Searches for an update.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous request.</returns>
    public Task CheckAsync(CancellationToken cancellationToken)
    {
        return SendAsync(updates.CheckAsync, cancellationToken);
    }

    /// <summary>
    ///     Downloads the installer of the update.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous request.</returns>
    public Task DownloadAsync(CancellationToken cancellationToken)
    {
        return SendAsync(updates.DownloadAsync, cancellationToken);
    }

    /// <summary>
    ///     Installs the update after the last Revit of its version closes.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous request.</returns>
    public Task InstallAsync(CancellationToken cancellationToken)
    {
        return SendAsync(updates.InstallAsync, cancellationToken);
    }

    /// <summary>
    ///     Cancels the download or the waiting for the end of Revit.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous request.</returns>
    public Task CancelAsync(CancellationToken cancellationToken)
    {
        return SendAsync(updates.CancelAsync, cancellationToken);
    }

    /// <inheritdoc />
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return SendAsync(async cancellationToken =>
        {
            var state = await updates.GetStateAsync(cancellationToken);
            synchronizationContext.Post(_ => Initialize(state), null);
        }, stoppingToken);
    }

    private async Task SendAsync(Func<CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        try
        {
            await send(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ReportFailure(exception);
        }
    }

    private void ReportFailure(Exception exception)
    {
        LogRequestFailed(exception);
        synchronizationContext.Post(_ => Update(State with { Stage = UpdateStage.Failed, Failure = new UpdateFailure { Step = UpdateStep.Check, Cause = UpdateFailureCause.BackgroundProcess, CanRetry = true } }), null);
    }

    private void Initialize(UpdateState state)
    {
        // An event before the first response is newer than this response
        if (!_hasState)
        {
            Update(state);
        }
    }

    private void Update(UpdateState state)
    {
        _hasState = true;
        State = state;
        AvailableRelease = state switch
        {
            { Stage: UpdateStage.Checking } => AvailableRelease,
            { Stage: UpdateStage.Available or UpdateStage.Ready } or { Failure.Step: UpdateStep.Download or UpdateStep.Installation } => state.Release,
            _ => null
        };

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnUpdatesStateChanged(object? sender, UpdateState state)
    {
        synchronizationContext.Post(_ => Update(state), null);
    }

    [LoggerMessage(LogLevel.Warning, "A request for the update of RevitLookup failed")]
    private partial void LogRequestFailed(Exception exception);
}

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

using StreamJsonRpc;

namespace RevitLookup.Contracts.Updates;

/// <summary>
///     Passes the calls of a window to the current background process.
/// </summary>
/// <param name="timeout">The time to wait for the connection to the background process.</param>
/// <param name="timeProvider">The clock of the timeout.</param>
/// <remarks>If the background process ends, a call waits for the next one.</remarks>
internal sealed class UpdateRelay(TimeSpan timeout, TimeProvider timeProvider) : IUpdates
{
    private readonly Lock _lock = new();
    private TaskCompletionSource<IUpdates> _connection = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <inheritdoc />
    public event EventHandler<UpdateState>? StateChanged;

    /// <summary>
    ///     Passes the next calls to a background process and reports its state.
    /// </summary>
    /// <param name="updates">The contract of the connected background process.</param>
    public void Connect(IUpdates updates)
    {
        updates.StateChanged += OnUpdatesStateChanged;

        lock (_lock)
        {
            if (_connection.Task.IsCompleted)
            {
                _connection = new TaskCompletionSource<IUpdates>(TaskCreationOptions.RunContinuationsAsynchronously);
            }

            _connection.SetResult(updates);
        }

        _ = ReportStateAsync(updates);
    }

    /// <summary>
    ///     Stops the calls to a background process.
    /// </summary>
    /// <param name="updates">The contract of the background process.</param>
    public void Disconnect(IUpdates updates)
    {
        updates.StateChanged -= OnUpdatesStateChanged;

        lock (_lock)
        {
            _connection = new TaskCompletionSource<IUpdates>(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    /// <summary>
    ///     Reports that Windows Installer replaces the files of the background process.
    /// </summary>
    public void ReportInstallation()
    {
        lock (_lock)
        {
            if (!_connection.TrySetResult(RunningInstallation.Instance))
            {
                return;
            }
        }

        StateChanged?.Invoke(this, RunningInstallation.State);
    }

    /// <inheritdoc />
    /// <exception cref="TimeoutException">No background process connected within the timeout.</exception>
    public async Task<UpdateState> GetStateAsync(CancellationToken cancellationToken)
    {
        var updates = await WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);

        return await updates.GetStateAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    /// <exception cref="TimeoutException">No background process connected within the timeout.</exception>
    public async Task CheckAsync(CancellationToken cancellationToken)
    {
        var updates = await WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
        await updates.CheckAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    /// <exception cref="TimeoutException">No background process connected within the timeout.</exception>
    public async Task DownloadAsync(CancellationToken cancellationToken)
    {
        var updates = await WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
        await updates.DownloadAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    /// <exception cref="TimeoutException">No background process connected within the timeout.</exception>
    public async Task InstallAsync(CancellationToken cancellationToken)
    {
        var updates = await WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
        await updates.InstallAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    /// <exception cref="TimeoutException">No background process connected within the timeout.</exception>
    public async Task CancelAsync(CancellationToken cancellationToken)
    {
        var updates = await WaitForConnectionAsync(cancellationToken).ConfigureAwait(false);
        await updates.CancelAsync(cancellationToken).ConfigureAwait(false);
    }

    private Task<IUpdates> WaitForConnectionAsync(CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            return _connection.Task.WaitAsync(timeout, timeProvider, cancellationToken);
        }
    }

    private async Task ReportStateAsync(IUpdates updates)
    {
        try
        {
            StateChanged?.Invoke(this, await updates.GetStateAsync(CancellationToken.None).ConfigureAwait(false));
        }
        catch (Exception exception) when (exception is RemoteRpcException or ObjectDisposedException or IOException)
        {
            // The registration logs the closed connection. A background process without updates rejects the call
        }
    }

    private void OnUpdatesStateChanged(object? sender, UpdateState eventArgs)
    {
        StateChanged?.Invoke(this, eventArgs);
    }

    /// <summary>
    ///     Represents the update between the end of the background process and the end of the installation.
    /// </summary>
    private sealed class RunningInstallation : IUpdates
    {
        /// <summary>
        ///     Gets the only instance.
        /// </summary>
        public static RunningInstallation Instance { get; } = new();

        /// <summary>
        ///     Gets the state of the update.
        /// </summary>
        public static UpdateState State { get; } = new() { Stage = UpdateStage.Installing };

        /// <inheritdoc />
        public event EventHandler<UpdateState>? StateChanged
        {
            add { }
            remove { }
        }

        /// <inheritdoc />
        public Task<UpdateState> GetStateAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(State);
        }

        /// <inheritdoc />
        public Task CheckAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task DownloadAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task InstallAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task CancelAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}

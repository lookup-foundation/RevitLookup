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
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Processes;
using Windows.Win32;

namespace RevitLookup.Contracts.Desktop;

/// <summary>
///     Starts the window process of the add-in and observes its connection.
/// </summary>
/// <param name="executablePath">The path of <c>RevitLookup.Desktop</c>.</param>
/// <param name="createContracts">The function that creates the implementations of the contracts for one connection.</param>
/// <param name="timeProvider">The clock of the failures.</param>
/// <param name="logger">The logger of the process and its connection.</param>
public sealed partial class DesktopLauncher(string executablePath, Func<AddinContracts> createContracts, TimeProvider timeProvider, ILogger logger) : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly RestartPolicy _restartPolicy = new(timeProvider);
    private readonly CancellationTokenSource _shutdown = new();
    private DesktopProcess? _process;

    /// <summary>
    ///     An event that is raised after the third failure within five minutes, after a handshake with a different major version of the protocol, and after a failed start that a person requested.
    /// </summary>
    /// <remarks>The thread pool raises the event.</remarks>
    public event EventHandler<DesktopFailedEventArgs>? Failed;

    /// <summary>
    ///     An event that is raised when the connection of the process closes before <see cref="Dispose" />.
    /// </summary>
    /// <remarks>The thread pool raises the event.</remarks>
    internal event EventHandler? Disconnected;

    /// <summary>
    ///     Gets the time for the connection and the handshake of a process.
    /// </summary>
    internal TimeSpan ConnectTimeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     Gets the name of the folder of the settings and the logs, or <see langword="null" /> if the process inherits the environment variable.
    /// </summary>
    /// <remarks>An emulator can receive the name from its command line, which the process doesn't inherit.</remarks>
    internal string? ProductFolderName { get; init; }

    /// <summary>
    ///     Gets the identifier of the last started process.
    /// </summary>
    internal int? ProcessId { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the process is connected.
    /// </summary>
    internal bool IsConnected => _process is { IsConnected: true };

    /// <summary>
    ///     Starts the window process if it isn't running.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous start operation.
    ///     The task result is <see langword="true" /> if the process is connected; otherwise, <see langword="false" />.
    /// </returns>
    /// <remarks>The log contains the cause of a failed start.</remarks>
    public Task<bool> StartAsync(CancellationToken cancellationToken)
    {
        return StartAsync(isRequestedByPerson: false, cancellationToken);
    }

    /// <summary>
    ///     Starts the window process if it isn't running.
    /// </summary>
    /// <param name="isRequestedByPerson"><see langword="true" /> to raise <see cref="Failed" /> after any failed start; otherwise, <see langword="false" />.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous start operation.
    ///     The task result is <see langword="true" /> if the process is connected; otherwise, <see langword="false" />.
    /// </returns>
    internal async Task<bool> StartAsync(bool isRequestedByPerson, CancellationToken cancellationToken)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _shutdown.Token);
        await _gate.WaitAsync(cancellation.Token).ConfigureAwait(false);

        try
        {
            if (IsConnected)
            {
                return true;
            }

            _process?.Dispose();
            _process = null;
            _process = DesktopProcess.Start(executablePath, ProductFolderName);
            ProcessId = _process.Id;

            var connection = await _process.ConnectAsync(createContracts, ConnectTimeout, logger, cancellation.Token).ConfigureAwait(false);
            LogConnected(_process.Id);
            _ = ObserveAsync(connection);

            return true;
        }
        catch (ContractException exception)
        {
            // The window closes the connection after a mismatch
            LogVersionMismatch(exception);
            Failed?.Invoke(this, new DesktopFailedEventArgs { Exception = exception });

            return false;
        }
        catch (Exception exception)
        {
            _process?.Kill();
            _process = null;

            if (cancellation.IsCancellationRequested)
            {
                throw;
            }

            RecordFailure(exception, isRequestedByPerson);

            return false;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    ///     Permits the window process to take the focus.
    /// </summary>
    /// <remarks>
    ///     Windows accepts the permission from a process that can take the focus itself, for example from the active Revit.
    ///     The permission ends with the next input of the person in another process.
    ///     See <see href="https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-allowsetforegroundwindow">AllowSetForegroundWindow</see>.
    /// </remarks>
    internal void AllowForeground()
    {
        if (OperatingSystem.IsWindowsVersionAtLeast(5) && ProcessId is { } processId)
        {
            PInvoke.AllowSetForegroundWindow((uint)processId);
        }
    }

    /// <summary>
    ///     Ends the window process as a crash does.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous kill operation.</returns>
    internal async Task KillProcessAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            _process?.Kill();
            _process = null;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    /// <remarks>The window process ends after its connection closes.</remarks>
    public void Dispose()
    {
        _shutdown.Cancel();
        _process?.Dispose();
    }

    private async Task ObserveAsync(AddinServer connection)
    {
        await connection.Completion.ConfigureAwait(false);

        if (!_shutdown.IsCancellationRequested)
        {
            Disconnected?.Invoke(this, EventArgs.Empty);
            RecordFailure(new InvalidOperationException("The window process ended unexpectedly."), isRequestedByPerson: false);
        }
    }

    private void RecordFailure(Exception exception, bool isRequestedByPerson)
    {
        LogFailure(exception);

        if (_restartPolicy.RecordFailure() || isRequestedByPerson)
        {
            Failed?.Invoke(this, new DesktopFailedEventArgs { Exception = exception });
        }
    }

    [LoggerMessage(LogLevel.Information, "The window process {ProcessId} is connected")]
    private partial void LogConnected(int processId);

    [LoggerMessage(LogLevel.Error, "The version of the window differs from the version of the add-in")]
    private partial void LogVersionMismatch(Exception exception);

    [LoggerMessage(LogLevel.Error, "The window process failed")]
    private partial void LogFailure(Exception exception);
}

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
using System.Diagnostics;
using System.IO.Pipes;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Folders;
using RevitLookup.Contracts.Pipes;

namespace RevitLookup.Contracts.Desktop;

/// <summary>
///     Represents a window process and the connection to it.
/// </summary>
internal sealed class DesktopProcess : IDisposable
{
    private readonly CancellationTokenSource _exit = new();
    private readonly NamedPipeServerStream _pipe;
    private readonly Process _process;
    private AddinServer? _server;

    private DesktopProcess(string executablePath, string pipeName, string? productFolderName)
    {
        _pipe = PipeServer.Create(pipeName);
        _process = new Process
        {
            StartInfo = new ProcessStartInfo(executablePath, pipeName)
            {
                UseShellExecute = false
            },
            EnableRaisingEvents = true
        };

        if (productFolderName is not null)
        {
            _process.StartInfo.Environment[ProductFolderOptions.NameVariable] = productFolderName;
        }

        _process.Exited += (_, _) => _exit.Cancel();
    }

    /// <summary>
    ///     Gets a value indicating whether the connection is open.
    /// </summary>
    public bool IsConnected => _server is { Completion.IsCompleted: false };

    /// <summary>
    ///     Gets the identifier of the process.
    /// </summary>
    public int Id => _process.Id;

    /// <summary>
    ///     Starts a window process.
    /// </summary>
    /// <param name="executablePath">The path of <c>RevitLookup.Desktop</c>.</param>
    /// <param name="productFolderName">The name of the folder of the settings and the logs, or <see langword="null" /> if the process inherits the environment variable.</param>
    /// <returns>The process, which connects to a pipe with a random name.</returns>
    public static DesktopProcess Start(string executablePath, string? productFolderName)
    {
        var process = new DesktopProcess(executablePath, $"RevitLookup.{Guid.NewGuid():N}", productFolderName);

        try
        {
            process._process.Start();

            return process;
        }
        catch
        {
            process.Dispose();
            throw;
        }
    }

    /// <summary>
    ///     Waits for the connection and the handshake of the process.
    /// </summary>
    /// <param name="createContracts">The function that creates the implementations of the contracts for the connection.</param>
    /// <param name="timeout">The time for the connection and the handshake.</param>
    /// <param name="logger">The logger of the connection.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous handshake.
    ///     The task result contains the open connection.
    /// </returns>
    /// <exception cref="InvalidOperationException">The process ended before the handshake.</exception>
    /// <exception cref="TimeoutException">The timeout elapsed before the handshake.</exception>
    /// <exception cref="ContractException">The major versions of the protocol differ.</exception>
    public async Task<AddinServer> ConnectAsync(Func<AddinContracts> createContracts, TimeSpan timeout, ILogger logger, CancellationToken cancellationToken)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _exit.Token);
        cancellation.CancelAfter(timeout);

        try
        {
            await _pipe.WaitForConnectionAsync(cancellation.Token).ConfigureAwait(false);
            _server = AddinServer.Open(_pipe, createContracts.Invoke(), logger);
            await _server.Handshake.WaitAsync(cancellation.Token).ConfigureAwait(false);

            return _server;
        }
        catch (OperationCanceledException) when (_exit.IsCancellationRequested)
        {
            throw new InvalidOperationException($"The window process ended with the exit code {_process.ExitCode} before the handshake.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"The window process did not connect within {timeout.TotalSeconds} seconds.");
        }
    }

    /// <summary>
    ///     Ends the process and closes its connection.
    /// </summary>
    public void Kill()
    {
        try
        {
            _process.Kill();
        }
        catch (Exception exception) when (exception is InvalidOperationException or Win32Exception)
        {
            // The process already ended
        }

        Dispose();
    }

    /// <inheritdoc />
    /// <remarks>The process ends after its connection closes.</remarks>
    public void Dispose()
    {
        _server?.Dispose();
        _pipe.Dispose();
        _process.Dispose();
    }
}

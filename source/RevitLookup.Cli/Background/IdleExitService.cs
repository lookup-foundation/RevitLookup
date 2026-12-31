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

using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Updates;
using RevitLookup.Updates;

namespace RevitLookup.Cli.Background;

/// <summary>
///     Ends the background process after five minutes without a connection and without work on an update.
/// </summary>
/// <param name="server">The server with the open connections.</param>
/// <param name="lifetime">The lifetime of the process.</param>
/// <param name="timeProvider">The clock of the timeout.</param>
/// <param name="logger">The logger of the end.</param>
/// <param name="updates">The update of RevitLookup, or <see langword="null" /> if the program is outside an installation.</param>
internal sealed partial class IdleExitService(BackgroundServer server, IHostApplicationLifetime lifetime, TimeProvider timeProvider, ILogger<IdleExitService> logger, UpdateService? updates = null) : BackgroundService
{
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromMinutes(5);

    private readonly Channel<bool> _changes = System.Threading.Channels.Channel.CreateBounded<bool>(new BoundedChannelOptions(capacity: 1) { FullMode = BoundedChannelFullMode.DropWrite });

    private bool HasWork => server.ConnectionCount > 0 || updates is { IsActive: true };

    /// <inheritdoc />
    /// <remarks>Each change of the connections or of the update starts the timeout again.</remarks>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        server.ConnectionCountChanged += OnServerConnectionCountChanged;
        updates?.StateChanged += OnUpdatesStateChanged;

        try
        {
            while (await WaitForChangeAsync(HasWork ? Timeout.InfiniteTimeSpan : IdleTimeout, stoppingToken) || HasWork)
            {
                _changes.Reader.TryRead(out _);
            }
        }
        finally
        {
            server.ConnectionCountChanged -= OnServerConnectionCountChanged;
            updates?.StateChanged -= OnUpdatesStateChanged;
        }

        LogIdle(logger, IdleTimeout);
        lifetime.StopApplication();
    }

    private async Task<bool> WaitForChangeAsync(TimeSpan timeout, CancellationToken stoppingToken)
    {
        try
        {
            await _changes.Reader.WaitToReadAsync(stoppingToken).AsTask().WaitAsync(timeout, timeProvider, stoppingToken);

            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    private void OnServerConnectionCountChanged(object? sender, EventArgs eventArgs)
    {
        _changes.Writer.TryWrite(true);
    }

    private void OnUpdatesStateChanged(object? sender, UpdateState eventArgs)
    {
        _changes.Writer.TryWrite(true);
    }

    [LoggerMessage(LogLevel.Information, "The background process ends after {IdleTimeout} without a connection")]
    private static partial void LogIdle(ILogger logger, TimeSpan idleTimeout);
}

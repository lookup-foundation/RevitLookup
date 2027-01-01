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

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.Desktop.BottomPanel.Events;
using RevitLookup.Desktop.Sections.About.Updates;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Updates;
using RevitLookup.Updates.Releases;

namespace RevitLookup.Playground.Gallery.Emulators;

/// <summary>
///     Starts the emulated Revit with the services of the RevitLookup window for <see cref="PageWindow" />, and ends them together with the gallery.
/// </summary>
/// <param name="httpClientFactory">The factory of the client for the emulated GitHub.</param>
/// <param name="loggerFactory">The factory of the loggers.</param>
/// <param name="logger">The logger of the services.</param>
/// <remarks>The scope of the gallery window ends synchronously. The host of the gallery ends asynchronously, therefore it ends the emulated Revit.</remarks>
internal sealed partial class PageRevit(IHttpClientFactory httpClientFactory, ILoggerFactory loggerFactory, ILogger<PageRevit> logger) : IHostedService
{
    private PageDesktop? _desktop;
    private GitHubServer? _server;
    private EmulatedUpdates? _updates;
    private Task _windowServices = Task.CompletedTask;

    /// <inheritdoc />
    Task IHostedService.StartAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    async Task IHostedService.StopAsync(CancellationToken cancellationToken)
    {
        await CloseAsync();

        if (_server is not null)
        {
            await _server.DisposeAsync();
        }
    }

    /// <summary>
    ///     Ends the previous Revit and starts a new one.
    /// </summary>
    /// <param name="revitVersion">The year of Revit.</param>
    /// <param name="modelSize">The size of the open model.</param>
    /// <returns>
    ///     A task that represents the asynchronous start.
    ///     The task result contains the connected services of the window.
    /// </returns>
    public async Task<PageDesktop> StartAsync(int revitVersion, ModelSize modelSize)
    {
        await CloseAsync();

        _server ??= await GitHubServer.StartAsync(CancellationToken.None);
        _updates = new EmulatedUpdates(revitVersion, ReleaseCatalog.FirstVersion, CreateReleases(_server.Address), TimeProvider.System, loggerFactory);
        _desktop = new PageDesktop(revitVersion, modelSize, loggerFactory, _updates);
        await _desktop.ConnectAsync();

        return _desktop;
    }

    /// <summary>
    ///     Starts the services that open the window.
    /// </summary>
    /// <param name="desktop">The result of <see cref="StartAsync" />.</param>
    public void StartWindowServices(PageDesktop desktop)
    {
        _windowServices = RunWindowServicesAsync(desktop.Services);
    }

    private GitHubReleases CreateReleases(Uri address)
    {
        var client = httpClientFactory.CreateClient();
        client.BaseAddress = address;

        return new GitHubReleases(client);
    }

    private async Task CloseAsync()
    {
        _desktop?.Stop();
        await _windowServices;

        _desktop?.Dispose();
        _desktop = null;

        if (_updates is not null)
        {
            await _updates.DisposeAsync();
            _updates = null;
        }
    }

    private async Task RunWindowServicesAsync(IServiceProvider services)
    {
        var cancellationToken = services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        BackgroundService[] windowServices = [services.GetRequiredService<EventRecorder>(), services.GetRequiredService<UpdateMonitor>(), services.GetRequiredService<WindowService>()];

        try
        {
            foreach (var windowService in windowServices)
            {
                await windowService.StartAsync(cancellationToken);
            }

            await Task.WhenAll(windowServices.Select(static windowService => windowService.ExecuteTask!));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            LogWindowsFailed(exception);
        }
    }

    [LoggerMessage(LogLevel.Critical, "The window could not be opened")]
    private partial void LogWindowsFailed(Exception exception);
}

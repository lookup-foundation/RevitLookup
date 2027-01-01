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

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.Revit.Background;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Updates;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.ServiceDefaults.Telemetry;
using RevitLookup.Updates.Releases;

namespace RevitLookup.Playground.Revit;

/// <summary>
///     Contains the composition root of the emulator.
/// </summary>
internal static class EmulatorHost
{
    private static GitHubServer? _gitHub;
    private static IHost? _host;

    /// <summary>
    ///     Builds and starts the host.
    /// </summary>
    /// <param name="builder">The builder with the services of the emulator.</param>
    /// <remarks>
    ///     If the configuration contains no address of GitHub, the emulated GitHub starts in this process.
    ///     The method is synchronous, because the entry point of a program with a window can't be asynchronous: its thread is <c>STA</c>.
    /// </remarks>
    public static void Start(HostApplicationBuilder builder)
    {
        Task.Run(() => StartAsync(builder))
            .GetAwaiter()
            .GetResult();
    }

    /// <summary>
    ///     Stops the host and ends the window process.
    /// </summary>
    /// <remarks>The method is synchronous for the same reason as <see cref="Start" />. The asynchronous methods continue on the thread pool, because the dispatcher of Avalonia ended.</remarks>
    public static void Stop()
    {
        Task.Run(StopAsync)
            .GetAwaiter()
            .GetResult();
    }

    /// <summary>
    ///     Finds a service of the started host.
    /// </summary>
    /// <typeparam name="TService">The type of the service.</typeparam>
    /// <returns>The service.</returns>
    public static TService GetService<TService>() where TService : class
    {
        return _host!.Services.GetRequiredService<TService>();
    }

    /// <summary>
    ///     Creates the builder with the services of the emulator.
    /// </summary>
    /// <param name="args">The arguments of the command line.</param>
    /// <returns>The <see cref="HostApplicationBuilder" />.</returns>
    /// <remarks><see cref="Start" /> adds the connection to the emulated GitHub, because its address is known only after the start of the server.</remarks>
    public static HostApplicationBuilder CreateBuilder(string[] args)
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = "RevitLookup.Playground.Revit",
            EnvironmentName = Environments.Development,
            DisableDefaults = true
        });

        builder.Configuration.AddEnvironmentVariables();
        builder.Configuration.AddCommandLine(args);

        builder.Logging.AddSimpleConsole();
        builder.Logging.AddTelemetry();

        builder.Services.AddProductFolder(builder.Configuration, builder.Environment.EnvironmentName);
        builder.Services.AddDesktopSession();
        builder.Services.AddSessionRegistration();
        builder.Services.AddControlPanel();

        return builder;
    }

    private static async Task StartAsync(HostApplicationBuilder builder)
    {
        var address = builder.Configuration.GetValue<Uri>(ConfigurationPath.Combine(GitHubOptions.ConfigurationSectionName, nameof(GitHubOptions.Address)));
        if (address is null)
        {
            _gitHub = await GitHubServer.StartAsync(CancellationToken.None);
            address = _gitHub.Address;
        }

        builder.Services.AddEmulatedGitHub(address);

        _host = builder.Build();
        await _host.StartAsync();
    }

    private static async Task StopAsync()
    {
        await _host!.StopAsync();
        await ((IAsyncDisposable)_host).DisposeAsync();

        if (_gitHub is not null)
        {
            await _gitHub.DisposeAsync();
        }
    }
}

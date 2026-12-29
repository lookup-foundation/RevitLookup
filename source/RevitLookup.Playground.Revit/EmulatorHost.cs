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
using RevitLookup.Contracts.Folders;
using RevitLookup.Contracts.Telemetry;
using RevitLookup.Playground.Revit.Background;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.Playground.Revit.Updates;

namespace RevitLookup.Playground.Revit;

/// <summary>
///     Contains the composition root of the emulator.
/// </summary>
internal static class EmulatorHost
{
    private const string ProductFolderName = "RevitLookup.Playground";

    private static IHost? _host;

    /// <summary>
    ///     Builds and starts the host.
    /// </summary>
    /// <param name="builder">The builder with the services of the emulator.</param>
    public static void Start(HostApplicationBuilder builder)
    {
        _host = builder.Build();
        _host.Start();
    }

    /// <summary>
    ///     Stops the host and ends the window process.
    /// </summary>
    public static void Stop()
    {
        _host!.StopAsync()
            .GetAwaiter()
            .GetResult();

        _host.Dispose();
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
    public static HostApplicationBuilder CreateBuilder(string[] args)
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = "RevitLookup.Playground.Revit",
            EnvironmentName = Environments.Development,
            DisableDefaults = true
        });

        // The window of the emulator doesn't change the settings of an installed RevitLookup
        builder.Configuration.AddInMemoryCollection([new KeyValuePair<string, string?>(ConfigurationPath.Combine(ProductFolderOptions.ConfigurationSectionName, nameof(ProductFolderOptions.Name)), ProductFolderName)]);
        builder.Configuration.AddEnvironmentVariables();
        builder.Configuration.AddCommandLine(args);

        builder.Logging.AddSimpleConsole();
        builder.Logging.AddTelemetry();

        builder.Services.AddProductFolder(builder.Configuration);
        builder.Services.AddEmulatedGitHub(builder.Configuration);
        builder.Services.AddDesktopSession();
        builder.Services.AddEmulatedRegistration();
        builder.Services.AddControlPanel();

        return builder;
    }
}

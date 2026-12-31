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

using System.IO;
using Autodesk.Revit.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nice3point.Revit.Logging;
using RevitLookup.Backend;
using RevitLookup.Background;
using RevitLookup.Desktop;
using RevitLookup.Ribbon;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.ServiceDefaults.Telemetry;

namespace RevitLookup;

/// <summary>
///     Contains the composition root of the add-in.
/// </summary>
internal static class Host
{
    private static IHost? _host;

    /// <summary>
    ///     Builds and starts the host.
    /// </summary>
    /// <param name="application">The application that starts the add-in.</param>
    /// <returns>A task that represents the asynchronous start operation.</returns>
    public static async Task StartAsync(UIControlledApplication application)
    {
        _host = CreateBuilder(application).Build();
        await _host.StartAsync();
    }

    /// <summary>
    ///     Stops the host and closes the connections of the window and the command line.
    /// </summary>
    /// <returns>A task that represents the asynchronous stop operation.</returns>
    public static async Task StopAsync()
    {
        if (_host is null)
        {
            return;
        }

        await _host.StopAsync();
        _host.Dispose();
    }

    /// <summary>
    ///     Finds a service of the started host.
    /// </summary>
    /// <typeparam name="TService">The type of the service.</typeparam>
    /// <returns>The service.</returns>
    /// <remarks>Only a command calls the method, because Revit creates a command with its parameterless constructor.</remarks>
    public static TService GetService<TService>() where TService : class
    {
        return _host!.Services.GetRequiredService<TService>();
    }

    private static HostApplicationBuilder CreateBuilder(UIControlledApplication application)
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = ProductFolderOptions.DefaultName,
            ContentRootPath = Path.GetDirectoryName(typeof(Host).Assembly.Location),
            EnvironmentName = BuildEnvironment.Name,
            DisableDefaults = true
        });

        builder.Logging.AddRevitJournal(application.ControlledApplication);
        builder.Logging.AddFilter<RevitJournalLoggerProvider>(category: null, LogLevel.Error);
        builder.Logging.AddTelemetry();

        // Revit rejects a change of its event subscriptions outside its thread, and a sequential stop continues on the thread pool
        builder.Services.Configure<HostOptions>(static options => options.ServicesStopConcurrently = true);

        builder.Services.AddBackend<Document>();
        builder.Services.AddRevit(application);
        builder.Services.AddWindowProcess();
        builder.Services.AddBackgroundProcess();
        builder.Services.AddRibbon();

        return builder;
    }
}

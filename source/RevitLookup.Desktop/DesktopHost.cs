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
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.BottomPanel;
using RevitLookup.Desktop.BottomPanel.Events;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sections.About;
using RevitLookup.Desktop.Sections.About.Updates;
using RevitLookup.Desktop.Sections.Modules;
using RevitLookup.Desktop.Sections.Reference;
using RevitLookup.Desktop.Sections.RevitIni;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Windows;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.ServiceDefaults.Logging;
using RevitLookup.ServiceDefaults.Telemetry;

namespace RevitLookup.Desktop;

/// <summary>
///     Contains the composition root of the window process.
/// </summary>
internal static class DesktopHost
{
    /// <summary>
    ///     Creates the builder with the services of the window process.
    /// </summary>
    /// <param name="pipeName">The name of the pipe of the add-in.</param>
    /// <param name="environmentName">The name of the environment. The configuration of <c>Production</c> contains no environment variables.</param>
    /// <returns>The <see cref="HostApplicationBuilder" />.</returns>
    /// <exception cref="InvalidOperationException">The thread has no synchronization context.</exception>
    /// <remarks>The thread that calls the method is the user interface thread of the services.</remarks>
    public static HostApplicationBuilder CreateBuilder(string pipeName, string environmentName)
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = "RevitLookup.Desktop",
            EnvironmentName = environmentName,
            DisableDefaults = true
        });

        if (!builder.Environment.IsProduction())
        {
            builder.Configuration.AddEnvironmentVariables();
            builder.Logging.AddTelemetry("desktop");
        }

        builder.Services.AddProductFolder(builder.Configuration, environmentName);
        builder.AddFileLogging("Desktop");

        // The host reports the failure of a background service twice: as an error with the exception and as a critical message about the end of the process
        builder.Logging.AddFilter("Microsoft.Extensions.Hosting.Internal.Host", static level => level is >= LogLevel.Information and < LogLevel.Critical);

        builder.Services.AddSingleton(SynchronizationContext.Current ?? throw new InvalidOperationException("The services require the user interface thread."));
        builder.Services.AddSession(pipeName);
        builder.Services.AddSettings();
        builder.Services.AddAppearance();
        builder.Services.AddWindows();
        builder.Services.AddExplorer();
        builder.Services.AddInspector();
        builder.Services.AddGeometry();
        builder.Services.AddReference();
        builder.Services.AddEvents();
        builder.Services.AddBottomPanel();
        builder.Services.AddModules();
        builder.Services.AddRevitIni();
        builder.Services.AddUpdates();
        builder.Services.AddAbout();

        return builder;
    }
}

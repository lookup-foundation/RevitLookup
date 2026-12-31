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
using Microsoft.Extensions.Options;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Folders;
using RevitLookup.Contracts.Telemetry;
using RevitLookup.Desktop.About;
using RevitLookup.Desktop.About.Updates;
using RevitLookup.Desktop.Appearance;
using RevitLookup.Desktop.Application;
using RevitLookup.Desktop.Events;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Geometry;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Logging;
using RevitLookup.Desktop.Model;
using RevitLookup.Desktop.Modules;
using RevitLookup.Desktop.Reference;
using RevitLookup.Desktop.RevitIni;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Windows.BottomPanel;

namespace RevitLookup.Desktop;

/// <summary>
///     Contains the composition root of the window process.
/// </summary>
internal static class DesktopHost
{
    private static IHost? _host;

    /// <summary>
    ///     Builds the host and connects it to the add-in.
    /// </summary>
    /// <param name="connect">The function that opens the stream to the add-in.</param>
    public static void Start(Func<CancellationToken, Task<Stream>> connect)
    {
        _host = CreateBuilder(connect, BuildEnvironment.Name).Build();
        _host.Start();
    }

    /// <summary>
    ///     Stops the host and closes the connection.
    /// </summary>
    public static void Stop()
    {
        _host?.StopAsync()
            .GetAwaiter()
            .GetResult();

        _host?.Dispose();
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
    ///     Creates the builder with the services of the window process.
    /// </summary>
    /// <param name="connect">The function that opens the stream to the add-in.</param>
    /// <param name="environmentName">The name of the environment. The configuration of <c>Production</c> contains no environment variables.</param>
    /// <returns>The <see cref="HostApplicationBuilder" />.</returns>
    public static HostApplicationBuilder CreateBuilder(Func<CancellationToken, Task<Stream>> connect, string environmentName)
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
        builder.Services.AddSingleton(static provider => ProductFolders.Create(provider.GetRequiredService<IOptions<ProductFolderOptions>>().Value));
        builder.AddFileLogging();

        builder.Services.AddSession(connect);
        builder.Services.AddSettings();
        builder.Services.AddAppearance();
        builder.Services.AddWindows();
        builder.Services.AddExplorer();
        builder.Services.AddInspector();
        builder.Services.AddGeometry();
        builder.Services.AddReference();
        builder.Services.AddEvents();
        builder.Services.AddBottomPanel();
        builder.Services.AddRevitIni();
        builder.Services.AddUpdates();

        builder.Services.AddSection<ModelView, ModelViewModel>();
        builder.Services.AddSection<ApplicationView, ApplicationViewModel>();
        builder.Services.AddSection<ReferenceView, ReferenceViewModel>();
        builder.Services.AddSection<ModulesView, ModulesViewModel>();
        builder.Services.AddSection<RevitIniView, RevitIniViewModel>();
        builder.Services.AddSection<SettingsView, SettingsViewModel>();
        builder.Services.AddSection<AboutView, AboutViewModel>();

        return builder;
    }
}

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
using Microsoft.Extensions.Hosting;
using RevitLookup.Cli.Updates;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.ServiceDefaults.Logging;
using RevitLookup.ServiceDefaults.Telemetry;

namespace RevitLookup.Cli.Background;

/// <summary>
///     Contains the composition root of the background process.
/// </summary>
internal static class BackgroundHost
{
    /// <summary>
    ///     The time to wait for the end of the previous background process.
    /// </summary>
    /// <remarks>The value is the default of <see cref="HostOptions.ShutdownTimeout" />.</remarks>
    private static readonly TimeSpan PreviousProcessTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     Connects the open Revit processes with the commands until five minutes after the last connection.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <remarks>If another process already does this work, the method ends without a connection.</remarks>
    public static void Run(string revitVersion)
    {
        using var host = CreateBuilder(revitVersion, InstalledProduct.Find(revitVersion, AppContext.BaseDirectory), BuildEnvironment.Name).Build();

        Run(revitVersion, host);
    }

    /// <summary>
    ///     Runs a host if no other background process of the same version runs.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <param name="host">The host with the services of the background process.</param>
    /// <remarks>The method blocks its thread, because the thread owns the mutex of the process.</remarks>
    public static void Run(string revitVersion, IHost host)
    {
        using var instance = BackgroundInstance.Acquire(BackgroundPipeName.Create(revitVersion), PreviousProcessTimeout);

        if (instance is not null)
        {
            host.Run();
        }
    }

    /// <summary>
    ///     Creates the builder with the services of the background process.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <param name="product">The installation that contains this program, or <see langword="null" /> for a background process without updates.</param>
    /// <param name="environmentName">The name of the environment. The configuration of <c>Production</c> contains no environment variables.</param>
    /// <returns>The <see cref="HostApplicationBuilder" />.</returns>
    public static HostApplicationBuilder CreateBuilder(string revitVersion, InstalledProduct? product, string environmentName)
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings
        {
            ApplicationName = "RevitLookup.Cli",
            EnvironmentName = environmentName,
            DisableDefaults = true
        });

        if (!builder.Environment.IsProduction())
        {
            builder.Configuration.AddEnvironmentVariables();
            builder.Logging.AddTelemetry("cli");
        }

        builder.Services.AddProductFolder(builder.Configuration, environmentName);
        builder.AddFileLogging("Background");

        if (product is not null)
        {
            builder.Services.AddUpdates(builder.Configuration, product, revitVersion);
        }

        builder.Services.AddBackgroundServer(revitVersion);

        return builder;
    }
}

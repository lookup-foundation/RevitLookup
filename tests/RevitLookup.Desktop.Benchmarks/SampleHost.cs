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
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Desktop.Benchmarks;

/// <summary>
///     Creates the services of the window for a benchmark.
/// </summary>
internal static class SampleHost
{
    /// <summary>
    ///     Creates the services with a sample in place of the objects of Revit.
    /// </summary>
    /// <param name="path">The folder of the settings and of the logs.</param>
    /// <param name="inspection">The sample.</param>
    /// <param name="timeProvider">The clock of the delays.</param>
    /// <returns>The host.</returns>
    public static IHost Create(string path, IInspection inspection, TimeProvider timeProvider)
    {
        var builder = CreateBuilder(path, new EmulatedAddin(revitVersion: 2027, ModelSize.Empty, TimeProvider.System, NullLoggerFactory.Instance));
        builder.Services.Replace(ServiceDescriptor.Singleton(inspection));
        builder.Services.Replace(ServiceDescriptor.Singleton(timeProvider));

        return builder.Build();
    }

    /// <summary>
    ///     Creates the services with the objects of an emulated Revit.
    /// </summary>
    /// <param name="path">The folder of the settings and of the logs.</param>
    /// <param name="addin">The emulated add-in.</param>
    /// <returns>The host.</returns>
    public static IHost Create(string path, EmulatedAddin addin)
    {
        return CreateBuilder(path, addin).Build();
    }

    private static HostApplicationBuilder CreateBuilder(string path, EmulatedAddin addin)
    {
        var builder = DesktopHost.CreateBuilder(pipeName: string.Empty, Environments.Production);
        builder.Services.Replace(ServiceDescriptor.Singleton<Func<CancellationToken, Task<Stream>>>(_ => Task.FromResult(addin.Connect())));
        builder.Services.RemoveAll<IHostedService>();
        builder.Services.AddSingleton(Options.Create(new ProductFolderOptions { RoamingDataPath = Path.Combine(path, "Roaming"), LocalDataPath = Path.Combine(path, "Local") }));

        return builder;
    }
}

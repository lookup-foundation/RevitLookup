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
using Microsoft.Extensions.Options;
using RevitLookup.Desktop.CommandLine;
using RevitLookup.Desktop.Sections.Settings.Mcp.Clients;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Desktop.Testing.Windows;

/// <summary>
///     Represents the folders of a window process that runs in the process of the test.
/// </summary>
/// <param name="path">The folder that contains the other ones.</param>
/// <param name="product">The folders with the settings and the logs, or <see langword="null" /> for the ones in <paramref name="path" />.</param>
internal sealed class DesktopFolders(string path, ProductFolderOptions? product = null)
{
    /// <summary>
    ///     Gets the folders with the settings and the logs.
    /// </summary>
    public ProductFolderOptions Product { get; } = product ?? new ProductFolderOptions { RoamingDataPath = Path.Combine(path, "Roaming"), LocalDataPath = Path.Combine(path, "Local") };

    /// <summary>
    ///     Gets the folders with the settings of the AI clients.
    /// </summary>
    public AiClientFolders Clients { get; } = AiClientFolders.Create(Path.Combine(path, "Profile"), Path.Combine(path, "Roaming"), Path.Combine(path, "Local"));

    /// <summary>
    ///     Gets the folder with the launcher.
    /// </summary>
    public string LauncherPath { get; } = Path.Combine(path, "Launcher");

    /// <summary>
    ///     Gets the folder in which a new terminal finds programs.
    /// </summary>
    public string TerminalPath { get; } = Path.Combine(path, "Terminal");

    /// <summary>
    ///     Creates the builder with the services of the window process that reads and writes only these folders.
    /// </summary>
    /// <param name="connect">The function that opens the stream to the add-in.</param>
    /// <returns>The <see cref="HostApplicationBuilder" />.</returns>
    public HostApplicationBuilder CreateBuilder(Func<Stream> connect)
    {
        var builder = Host.CreateBuilder(pipeName: string.Empty, Environments.Production);
        builder.Services.Replace(ServiceDescriptor.Singleton<Func<CancellationToken, Task<Stream>>>(_ => Task.FromResult(connect.Invoke())));
        builder.Services.AddSingleton(Options.Create(Product));
        builder.Services.Replace(ServiceDescriptor.Singleton(Clients));
        builder.Services.Replace(ServiceDescriptor.Singleton(new LauncherFolders([LauncherPath])));
        builder.Services.Replace(ServiceDescriptor.Singleton(new TerminalFolders(() => [TerminalPath])));

        return builder;
    }
}

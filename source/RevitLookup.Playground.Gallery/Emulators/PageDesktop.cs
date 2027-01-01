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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Settings.CommandLine;
using RevitLookup.Desktop.Settings.Mcp.Clients;
using RevitLookup.Desktop.Windows.Placement;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Playground.Revit.Model.Updates;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Playground.Gallery.Emulators;

/// <summary>
///     Represents the services of the RevitLookup window together with the emulated Revit that they connect to.
/// </summary>
/// <remarks>
///     The settings, the logs, and the files of the AI clients are in a temporary folder, which <see cref="Dispose" /> deletes.
///     The background services don't run, because a page of the gallery shows a part of the window without them.
/// </remarks>
internal sealed class PageDesktop : IDisposable
{
    private readonly IHost _host;
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Playground.Gallery.");
    private Task? _connection;

    /// <summary>
    ///     Initializes a new instance of the <see cref="PageDesktop" /> class.
    /// </summary>
    /// <param name="revitVersion">The year of Revit.</param>
    /// <param name="modelSize">The size of the open model.</param>
    /// <param name="loggerFactory">The factory of the loggers of the emulated add-in.</param>
    /// <param name="updates">The updates of RevitLookup, or <see langword="null" /> for an add-in that doesn't connect to GitHub.</param>
    public PageDesktop(int revitVersion, ModelSize modelSize, ILoggerFactory loggerFactory, EmulatedUpdates? updates = null)
    {
        Addin = new EmulatedAddin(revitVersion, modelSize, TimeProvider.System, loggerFactory, updates);

        var (roamingPath, localPath) = (GetPath("Roaming"), GetPath("Local"));
        var builder = DesktopHost.CreateBuilder(pipeName: string.Empty, Environments.Production);
        builder.Services.Replace(ServiceDescriptor.Singleton<Func<CancellationToken, Task<Stream>>>(_ => Task.FromResult(Addin.Connect())));
        builder.Services.RemoveAll<IHostedService>();
        builder.Services.AddSingleton(Options.Create(new ProductFolderOptions { RoamingDataPath = roamingPath, LocalDataPath = localPath }));
        builder.Services.Replace(ServiceDescriptor.Singleton(AiClientFolders.Create(GetPath("Profile"), roamingPath, localPath)));
        builder.Services.Replace(ServiceDescriptor.Singleton(new LauncherFolders([GetPath("Launcher")])));
        builder.Services.Replace(ServiceDescriptor.Singleton(new TerminalFolders(() => [GetPath("Terminal")])));
        builder.Services.Replace(ServiceDescriptor.Singleton<IRevitWindow, UnknownRevitWindow>());

        _host = builder.Build();
    }

    /// <summary>
    ///     Gets the emulated add-in.
    /// </summary>
    public EmulatedAddin Addin { get; }

    /// <summary>
    ///     Gets or sets the time in which Revit reads a member.
    /// </summary>
    public MemberDelay MemberDelay
    {
        get => Addin.Revit.Settings.MemberDelay;
        set => Addin.Revit.Settings = Addin.Revit.Settings with { MemberDelay = value };
    }

    /// <summary>
    ///     Gets the services of the window.
    /// </summary>
    public IServiceProvider Services => _host.Services;

    /// <summary>
    ///     Gets the reader of the objects.
    /// </summary>
    public ObjectReader Reader => Services.GetRequiredService<ObjectReader>();

    /// <summary>
    ///     Connects the services to the emulated add-in.
    /// </summary>
    /// <returns>A task that represents the connection, which is one for all callers.</returns>
    public Task ConnectAsync()
    {
        return _connection ??= _host.StartAsync();
    }

    /// <summary>
    ///     Connects the services to the emulated add-in and opens an object.
    /// </summary>
    /// <param name="path">The path of the object.</param>
    /// <returns>A task whose result contains the object.</returns>
    public async Task<InspectedObject> OpenAsync(string path)
    {
        await ConnectAsync();

        return await Reader.OpenAsync(path, documentId: null, CancellationToken.None);
    }

    /// <summary>
    ///     Cancels the services that observe the end of the application.
    /// </summary>
    public void Stop()
    {
        Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
    }

    /// <inheritdoc />
    /// <remarks>The container of the gallery disposes the instance synchronously. The host has no background service to wait for.</remarks>
    public void Dispose()
    {
        Stop();
        _host.Dispose();
        Addin.Dispose();
        _folder.Delete(recursive: true);
    }

    private string GetPath(string name)
    {
        return Path.Combine(_folder.FullName, name);
    }
}

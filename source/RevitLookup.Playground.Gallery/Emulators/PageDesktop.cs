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

using LookupFoundation.UI.Avalonia.Playground.Appearance;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.CommandLine;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sections.Settings.Mcp.Clients;
using RevitLookup.Desktop.Settings;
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
///     The settings and the files of the AI clients are in a temporary folder, which <see cref="Dispose" /> deletes.
///     A page with a part of the window uses the services without the background ones, which open the window.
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
    /// <param name="loggerFactory">The factory of the loggers of the window and of the emulated add-in.</param>
    /// <param name="updates">The updates of RevitLookup, or <see langword="null" /> for an add-in that doesn't connect to GitHub.</param>
    /// <param name="appearanceService">The theme of the gallery for the window, or <see langword="null" /> for a page with a part of the window.</param>
    public PageDesktop(int revitVersion, ModelSize modelSize, ILoggerFactory loggerFactory, EmulatedUpdates? updates = null, IAppearanceService? appearanceService = null)
    {
        Addin = new EmulatedAddin(revitVersion, modelSize, TimeProvider.System, loggerFactory, updates);

        var (roamingPath, localPath) = (GetPath("Roaming"), GetPath("Local"));
        var builder = Desktop.Host.CreateBuilder(pipeName: string.Empty, Environments.Production);
        builder.Services.Replace(ServiceDescriptor.Singleton<Func<CancellationToken, Task<Stream>>>(_ => Task.FromResult(Addin.Connect())));
        builder.Services.Replace(ServiceDescriptor.Singleton(loggerFactory));
        builder.Services.AddSingleton(Options.Create(new ProductFolderOptions { RoamingDataPath = roamingPath, LocalDataPath = localPath }));
        builder.Services.Replace(ServiceDescriptor.Singleton(AiClientFolders.Create(GetPath("Profile"), roamingPath, localPath)));
        builder.Services.Replace(ServiceDescriptor.Singleton(new LauncherFolders([GetPath("Launcher")])));
        builder.Services.Replace(ServiceDescriptor.Singleton(new TerminalFolders(() => [GetPath("Terminal")])));
        builder.Services.Replace(ServiceDescriptor.Singleton<IRevitMainWindow, MissingRevitMainWindow>());

        if (appearanceService is null)
        {
            builder.Services.RemoveAll<IHostedService>();
        }
        else
        {
            // The settings contain the theme before the first window opens
            builder.Services.Insert(0, ServiceDescriptor.Singleton<IHostedService>(provider => new PageTheme(appearanceService, provider.GetRequiredService<SettingsFile<GeneralSettings>>())));
        }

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
    ///     Closes the windows and the connection to the emulated add-in.
    /// </summary>
    /// <returns>A task that represents the asynchronous stop.</returns>
    public Task StopAsync()
    {
        // StreamJsonRpc ends the pending requests during its disposal only on a thread without a synchronization context
        return Task.Run(() => _host.StopAsync());
    }

    /// <inheritdoc />
    /// <remarks>The container of the gallery disposes the instance synchronously. Its host has no background service to wait for. The owner of a window calls <see cref="StopAsync" /> first.</remarks>
    public void Dispose()
    {
        Services.GetRequiredService<IHostApplicationLifetime>().StopApplication();
        _host.Dispose();
        Addin.Dispose();
        _folder.Delete(recursive: true);
    }

    private string GetPath(string name)
    {
        return Path.Combine(_folder.FullName, name);
    }
}

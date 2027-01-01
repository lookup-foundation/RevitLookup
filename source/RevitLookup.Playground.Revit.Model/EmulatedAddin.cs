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
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nerdbank.Streams;
using RevitLookup.Backend;
using RevitLookup.Backend.Connections;
using RevitLookup.Backend.Desktop;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Ipc.Connections;
using RevitLookup.Ipc.Updates;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Events;
using RevitLookup.Playground.Revit.Model.Samples;
using RevitLookup.Playground.Revit.Model.Selection;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Playground.Revit.Model.Updates;

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Represents the add-in of an emulated Revit.
/// </summary>
/// <remarks>The emulator gives the contracts to the window process. A test of the window connects in the same process.</remarks>
internal sealed class EmulatedAddin : IDisposable
{
    private readonly IHost _host;
    private readonly RevitQueue _queue;
    private readonly EmulatedThread _thread;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedAddin" /> class.
    /// </summary>
    /// <param name="revitVersion">One of <see cref="RevitVersions" />.</param>
    /// <param name="modelSize">The size of the open project, or <see langword="null" /> for a Revit without a document.</param>
    /// <param name="timeProvider">The clock of the delays, the time limits, and the events.</param>
    /// <param name="loggerFactory">The factory of the loggers.</param>
    /// <param name="updates">The installed RevitLookup, or <see langword="null" /> for the version of the add-in without a background process.</param>
    /// <param name="process">The window process, or <see langword="null" /> for a window in the same process.</param>
    public EmulatedAddin(int revitVersion, ModelSize? modelSize, TimeProvider timeProvider, ILoggerFactory loggerFactory, EmulatedUpdates? updates = null, IWindowProcess? process = null)
    {
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        builder.Services.Configure<ConsoleLifetimeOptions>(static options => options.SuppressStatusMessages = true);

        builder.Services.AddSingleton(timeProvider);
        builder.Services.AddSingleton(loggerFactory);
        builder.Services.AddBackend<Document>();
        builder.Services.AddEmulatedRevit(revitVersion, updates is null ? ProductVersion.Current : $"{updates.LoadedVersion}");
        builder.Services.AddSingleton(process ?? new ConnectedWindow());
        builder.Services.AddSingleton(updates?.Contract ?? new UpdateRelay(EmulatedUpdates.ConnectionTimeout, timeProvider));

        _host = builder.Build();
        _host.Start();

        Revit = _host.Services.GetRequiredService<EmulatedRevit>();
        Selection = _host.Services.GetRequiredService<EmulatedSelection>();
        Events = _host.Services.GetRequiredService<EmulatedEvents>();
        _thread = _host.Services.GetRequiredService<EmulatedThread>();
        _queue = _host.Services.GetRequiredService<RevitQueue>();
        Session = _host.Services.GetRequiredService<EmulatedSession>();
        EntryPoints = _host.Services.GetRequiredService<SampleEntryPoints>();
        Window = _host.Services.GetRequiredService<WindowLauncher<Document>>();

        if (modelSize is { } size)
        {
            Revit.OpenDocument(size);
        }
    }

    /// <summary>
    ///     An event that is raised when a window process receives its contracts.
    /// </summary>
    public event EventHandler<AddinContracts>? WindowConnected;

    /// <summary>
    ///     Gets the versions of Revit that the emulator emulates.
    /// </summary>
    public static IReadOnlyList<int> RevitVersions { get; } = [2021, 2022, 2023, 2024, 2025, 2026, 2027];

    /// <summary>
    ///     Gets the Revit with the state that a developer changes.
    /// </summary>
    public EmulatedRevit Revit { get; }

    /// <summary>
    ///     Gets the objects that the API of this Revit starts from, and the samples.
    /// </summary>
    public SampleEntryPoints EntryPoints { get; }

    /// <summary>
    ///     Gets the services of the add-in and of the emulated Revit.
    /// </summary>
    public IServiceProvider Services => _host.Services;

    /// <summary>
    ///     Gets the versions, the capabilities, and the state of Revit.
    /// </summary>
    public EmulatedSession Session { get; }

    /// <summary>
    ///     Gets the actions of a person in the views of Revit.
    /// </summary>
    public EmulatedSelection Selection { get; }

    /// <summary>
    ///     Gets the events of Revit.
    /// </summary>
    public EmulatedEvents Events { get; }

    /// <summary>
    ///     Gets the object that opens the window for the commands on the ribbon.
    /// </summary>
    public WindowLauncher<Document> Window { get; }

    /// <summary>
    ///     Opens objects in the window.
    /// </summary>
    /// <param name="values">The elements, the documents, or the objects without a document.</param>
    /// <returns>A task that represents the asynchronous open operation.</returns>
    public Task OpenWindowAsync(params IEnumerable<object> values)
    {
        var revitObjects = _host.Services.GetRequiredService<IRevitObjects<Document>>();
        var paths = _host.Services.GetRequiredService<ObjectPaths<Document>>();

        return Revit.Run(() => Window.OpenAsync([..values.Select(value => new InspectedSource<Document>(value, revitObjects.GetDocument(value), paths.GetStart(value) ?? string.Empty))]));
    }

    /// <summary>
    ///     Creates the contracts of a new connection to the window process.
    /// </summary>
    /// <returns>The implementations with separate identifiers of the objects.</returns>
    public AddinContracts CreateWindowContracts()
    {
        var contracts = _host.Services.GetRequiredService<AddinContractsFactory<Document>>().CreateWindowContracts();
        WindowConnected?.Invoke(this, contracts);

        return contracts;
    }

    /// <summary>
    ///     Creates the contracts that one command of the command line calls.
    /// </summary>
    /// <returns>The implementations with separate identifiers of the objects.</returns>
    public AddinContracts CreateCommandContracts()
    {
        return _host.Services.GetRequiredService<AddinContractsFactory<Document>>().CreateCommandContracts();
    }

    /// <summary>
    ///     Determines whether a number of requests wait for the clock, a dialog, or a command.
    /// </summary>
    /// <param name="requestCount">The number of the requests without a response.</param>
    /// <returns><see langword="true" /> if Revit sends no response before the clock advances or a person closes the dialog; otherwise, <see langword="false" />.</returns>
    /// <remarks>If no request waits, the result is <see langword="true" /> only after the end of the last action of the queue. The delay applies to the next request.</remarks>
    public bool IsWaiting(int requestCount)
    {
        // The state is read before the number, because a request can end before the dialog opens
        var isBlocked = _thread.IsWaiting;
        var queuedCount = _queue.RequestCount;

        return queuedCount >= requestCount && (isBlocked || (queuedCount is 0 && _thread.IsIdle));
    }

    /// <summary>
    ///     Opens a connection in the same process.
    /// </summary>
    /// <param name="contracts">The contracts of the connection, or <see langword="null" /> for new ones.</param>
    /// <returns>The stream of the client.</returns>
    /// <remarks>The connection closes when the caller disposes the stream.</remarks>
    public Stream Connect(AddinContracts? contracts = null)
    {
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();
        AddinServer.Open(addinStream, contracts ?? CreateWindowContracts(), _host.Services.GetRequiredService<ILogger<AddinServer>>());

        return clientStream;
    }

    /// <inheritdoc />
    /// <remarks>The add-in deletes the files with the settings of Revit.</remarks>
    public void Dispose()
    {
        _host.StopAsync()
            .GetAwaiter()
            .GetResult();

        _host.Dispose();
    }

    /// <summary>
    ///     Represents a window that a test connects in the same process.
    /// </summary>
    private sealed class ConnectedWindow : IWindowProcess
    {
        /// <inheritdoc />
        public Task<bool> StartAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(true);
        }

        /// <inheritdoc />
        public void AllowForeground()
        {
        }
    }
}

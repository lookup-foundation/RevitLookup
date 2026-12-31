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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Nice3point.Revit.Logging;
using Nice3point.Revit.Toolkit.External;
using RevitLookup.Backend;
using RevitLookup.Backend.Desktop;
using RevitLookup.Backend.Events;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Selection;
using RevitLookup.Background;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Desktop;
using RevitLookup.Contracts.Folders;
using RevitLookup.Contracts.Telemetry;
using RevitLookup.Desktop;
using RevitLookup.Ribbon;
using RevitLookup.Sessions;

namespace RevitLookup;

/// <summary>
///     Represents the entry point of the add-in.
/// </summary>
[UsedImplicitly]
public sealed class Application : ExternalApplication
{
    private RibbonSettings? _ribbonSettings;
    private ServiceProvider? _services;

    /// <summary>
    ///     Gets the object that opens the window for the commands.
    /// </summary>
    /// <remarks>Revit creates a command with its parameterless constructor.</remarks>
    internal static WindowOpener<Document> Window { get; private set; } = null!;

    /// <inheritdoc />
    public override void OnStartup()
    {
        var addinDirectory = Path.GetDirectoryName(typeof(Application).Assembly.Location)!;

        _services = new ServiceCollection()
            .AddLogging(builder => builder
                .AddRevitJournal(Application.ControlledApplication)
                .AddTelemetry()
                .AddFilter<RevitJournalLoggerProvider>(category: null, LogLevel.Error))
            .AddBackend<Document>()
            .AddRevit(Application)
            .AddWindowProcess(addinDirectory)
            .AddBackgroundProcess(addinDirectory)
            .BuildServiceProvider();

        // Revit calls the handlers of an event in the order of the subscriptions. The session updates the open documents before the other services read them
        _services.GetRequiredService<RevitSession>();
        _services.GetRequiredService<IRevitElements<Document>>();
        _services.GetRequiredService<IRevitSelection<Document>>();
        _services.GetRequiredService<IRevitEventSenders>();

        Window = _services.GetRequiredService<WindowOpener<Document>>();
        var desktopLauncher = _services.GetRequiredService<DesktopLauncher>();
        var sessionRegistration = _services.GetRequiredService<SessionRegistration>();

        _ = Task.Run(() => desktopLauncher.StartAsync(CancellationToken.None));
        _ = Task.Run(sessionRegistration.RunAsync);

        var productFolder = ProductFolderOptions.FromEnvironment(BuildEnvironment.Name);
        var settingsPath = Path.Combine(productFolder.RoamingDataPath, Application.ControlledApplication.VersionNumber, "Settings", "General.json");
        _ribbonSettings = new RibbonSettings(settingsPath, _services.GetRequiredService<ILogger<RibbonSettings>>());
        new RevitRibbon(Application, _ribbonSettings).Create();
    }

    /// <inheritdoc />
    /// <remarks>The provider disposes the services in the reverse order of their creation: the connections, the events, and the queue.</remarks>
    public override void OnShutdown()
    {
        _ribbonSettings?.Dispose();
        _services?.Dispose();
    }
}

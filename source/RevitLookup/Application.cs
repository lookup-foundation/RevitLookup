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
using Microsoft.Extensions.Logging;
using Nice3point.Revit.Logging;
using Nice3point.Revit.Toolkit.External;
using RevitLookup.Backend.Desktop;
using RevitLookup.Backend.Editing;
using RevitLookup.Backend.Events;
using RevitLookup.Backend.Geometry;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Search;
using RevitLookup.Backend.Selection;
using RevitLookup.Backend.Threading;
using RevitLookup.Backend.Tools;
using RevitLookup.Backend.Tree;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Desktop;
using RevitLookup.Contracts.Folders;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Telemetry;
using RevitLookup.Contracts.Updates;
using RevitLookup.Desktop;
using RevitLookup.Events;
using RevitLookup.Geometry.Rendering;
using RevitLookup.Inspection;
using RevitLookup.Inspection.Elements;
using RevitLookup.Inspection.EntryPoints;
using RevitLookup.Inspection.Identifiers;
using RevitLookup.Inspection.Values;
using RevitLookup.Ribbon;
using RevitLookup.Selection;
using RevitLookup.Sessions;
using RevitLookup.Threading;
using RevitLookup.Tools;
#if REVIT2025_OR_GREATER
using Autodesk.Revit.UI;
using RevitLookup.Backend.Scripts;
using RevitLookup.Scripts;
#endif

namespace RevitLookup;

/// <summary>
///     Represents the entry point of the add-in.
/// </summary>
[UsedImplicitly]
public sealed class Application : ExternalApplication
{
    private DesktopLauncher? _desktopLauncher;
    private RevitEventSenders? _eventSenders;
    private ILoggerFactory? _loggerFactory;
    private RevitQueue? _queue;
    private RibbonSettings? _ribbonSettings;
    private SessionRegistration? _sessionRegistration;

    /// <summary>
    ///     Gets the object that opens the window for the commands.
    /// </summary>
    /// <remarks>Revit creates a command with its parameterless constructor.</remarks>
    internal static WindowOpener<Document> Window { get; private set; } = null!;

    /// <inheritdoc />
    public override void OnStartup()
    {
        _loggerFactory = LoggerFactory.Create(builder => builder
            .AddRevitJournal(Application.ControlledApplication)
            .AddTelemetry()
            .AddFilter<RevitJournalLoggerProvider>(category: null, LogLevel.Error));

        var revitThread = new RevitThread(Application.MainWindowHandle);
        _queue = new RevitQueue(revitThread, TimeProvider.System);
        var units = new RevitUnits();
        var session = new RevitSession(Application, _queue, units);
        var entryPoints = new RevitEntryPoints(new RunningRevit(Application));
        var identifiers = new RevitIdentifiers();
        var model = new RevitModel(session, entryPoints, identifiers, units);
        var elements = new RevitElements(Application.ControlledApplication, session);
        var selection = new WindowSelection(Application, revitThread, model);
        var views = new RevitViews(session);
        var geometryLogger = _loggerFactory.CreateLogger<RevitGeometry<Document>>();
        var callFinder = new AddinCallFinder(typeof(Document).Assembly);
        _eventSenders = new RevitEventSenders(Application.ControlledApplication, session);
        var configuration = Application.ControlledApplication.FindConfiguration();

        var addinDirectory = Path.GetDirectoryName(typeof(Application).Assembly.Location)!;
        _sessionRegistration = new SessionRegistration(Path.Combine(addinDirectory, "Cli", "RevitLookup.Cli.exe"), session, CreateContracts, TimeProvider.System, _loggerFactory.CreateLogger<SessionRegistration>());
        _desktopLauncher = new DesktopLauncher(Path.Combine(addinDirectory, "Desktop", "RevitLookup.Desktop.exe"), CreateWindowContracts, TimeProvider.System, _loggerFactory.CreateLogger<DesktopLauncher>());
        _desktopLauncher.Failed += DesktopFailureDialog.OnDesktopLauncherFailed;
        Window = new WindowOpener<Document>(new WindowProcess(_desktopLauncher), model, elements, selection, _loggerFactory.CreateLogger<WindowOpener<Document>>());

        _ = Task.Run(() => _desktopLauncher.StartAsync(CancellationToken.None));
        _ = Task.Run(_sessionRegistration.RunAsync);

        var productFolder = ProductFolderOptions.FromEnvironment(BuildEnvironment.Name);
        var settingsPath = Path.Combine(productFolder.RoamingDataPath, Application.ControlledApplication.VersionNumber, "Settings", "General.json");
        _ribbonSettings = new RibbonSettings(settingsPath, _loggerFactory.CreateLogger<RibbonSettings>());
        new RevitRibbon(Application, _ribbonSettings).Create();

        return;

        AddinContracts CreateWindowContracts()
        {
            var objects = new OpenObjects<Document>(_queue, model, selection);

            return CreateObjectContracts(objects, Window.CreateSession(session, objects), new RevitGeometry<Document>(objects, views, geometryLogger), _sessionRegistration.Updates);
        }

        AddinContracts CreateContracts()
        {
            return CreateObjectContracts(new OpenObjects<Document>(_queue, model, selection), session, geometry: null, updates: null);
        }

        AddinContracts CreateObjectContracts(OpenObjects<Document> objects, ISession objectSession, IGeometry? geometry, IUpdates? updates)
        {
            return new AddinContracts
            {
                Session = objectSession,
                Tree = new RevitTree<Document>(objects, elements, entryPoints),
                Inspection = new RevitInspection<Document>(objects, TimeProvider.System),
                Search = new RevitSearch<Document>(objects, elements),
                Selection = new RevitSelection<Document>(objects, selection),
                Geometry = geometry,
                Editing = new RevitEditing<Document>(objects, TimeProvider.System),
                Events = new RevitEvents<Document>(objects, _eventSenders, callFinder.FindCaller, TimeProvider.System),
                Tools = new RevitTools<Document>(objects, model, identifiers, configuration),
                Updates = updates,
#if REVIT2025_OR_GREATER
                Scripts = new RevitScripts<Document>(objects, new RevitTransactions(session), RevitContext.Application.VersionNumber, typeof(Document).Assembly, typeof(UIApplication).Assembly)
#endif
            };
        }
    }

    /// <inheritdoc />
    public override void OnShutdown()
    {
        _ribbonSettings?.Dispose();
        _sessionRegistration?.Dispose();
        _desktopLauncher?.Dispose();
        _eventSenders?.Dispose();
        _queue?.Dispose();
        _loggerFactory?.Dispose();
    }
}

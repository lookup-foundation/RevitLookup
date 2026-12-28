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
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Desktop;
using RevitLookup.Desktop;
using RevitLookup.Sessions;

namespace RevitLookup;

/// <summary>
///     Represents the entry point of the add-in.
/// </summary>
[UsedImplicitly]
public sealed class Application : ExternalApplication
{
    private DesktopLauncher? _desktopLauncher;
    private ILoggerFactory? _loggerFactory;
    private SessionRegistration? _sessionRegistration;

    /// <inheritdoc />
    public override void OnStartup()
    {
        _loggerFactory = LoggerFactory.Create(builder => builder
            .AddRevitJournal(Application.ControlledApplication)
            .AddFilter<RevitJournalLoggerProvider>(category: null, LogLevel.Error));

        var session = new RevitSession(Application);
        var contracts = new AddinContracts { Session = session };

        var addinDirectory = Path.GetDirectoryName(typeof(Application).Assembly.Location)!;
        _desktopLauncher = new DesktopLauncher(Path.Combine(addinDirectory, "Desktop", "RevitLookup.Desktop.exe"), contracts, TimeProvider.System, _loggerFactory.CreateLogger<DesktopLauncher>());
        _desktopLauncher.Failed += DesktopFailureDialog.OnDesktopLauncherFailed;

        _ = Task.Run(() => _desktopLauncher.StartAsync(CancellationToken.None));

        _sessionRegistration = new SessionRegistration(Path.Combine(addinDirectory, "Cli", "RevitLookup.Cli.exe"), session, () => contracts, TimeProvider.System, _loggerFactory.CreateLogger<SessionRegistration>());
        _ = Task.Run(_sessionRegistration.RunAsync);
    }

    /// <inheritdoc />
    public override void OnShutdown()
    {
        _sessionRegistration?.Dispose();
        _desktopLauncher?.Dispose();
        _loggerFactory?.Dispose();
    }
}

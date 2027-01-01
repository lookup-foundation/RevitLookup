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

using Autodesk.Revit.DB;
using Avalonia;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RevitLookup.Backend.Connections;
using RevitLookup.Backend.Desktop;
using RevitLookup.Contracts;
using RevitLookup.Ipc.Desktop;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Sessions;
using RevitLookup.Playground.Revit.Model.Updates;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Updates.Releases;

namespace RevitLookup.Playground.Revit.Desktop;

/// <summary>
///     Represents the emulated add-in together with its window process.
/// </summary>
/// <remarks>The user interface thread raises the events of Revit, of the installation, and of the window process. Their subscriptions remain after a restart of Revit.</remarks>
internal sealed class DesktopSession : IAsyncDisposable
{
    private readonly string _executablePath;
    private readonly ILoggerFactory _loggerFactory;
    private readonly string _productFolderName;
    private readonly TimeProvider _timeProvider;
    private readonly WindowSettings _windowSettings;
    private DesktopLauncher _launcher;

    /// <summary>
    ///     Initializes a new instance of the <see cref="DesktopSession" /> class.
    /// </summary>
    /// <param name="executablePath">The path of <c>RevitLookup.Desktop</c>.</param>
    /// <param name="productFolderName">The name of the folder of the settings and the logs.</param>
    /// <param name="windowSettings">The settings in this folder.</param>
    /// <param name="releases">The releases on the server.</param>
    /// <param name="timeProvider">The clock of the emulated Revit.</param>
    /// <param name="loggerFactory">The factory of the loggers.</param>
    /// <remarks>The session starts with the last version of Revit and the medium project.</remarks>
    public DesktopSession(string executablePath, string productFolderName, WindowSettings windowSettings, IReleaseSource releases, TimeProvider timeProvider, ILoggerFactory loggerFactory)
    {
        _executablePath = executablePath;
        _productFolderName = productFolderName;
        _timeProvider = timeProvider;
        _windowSettings = windowSettings;
        _loggerFactory = loggerFactory;

        Updates = new EmulatedUpdates(EmulatedAddin.RevitVersions[^1], ReleaseCatalog.FirstVersion, releases, timeProvider, loggerFactory);
        Updates.InstalledProductChanged += (_, _) => Post(() => InstalledProductChanged?.Invoke(this, EventArgs.Empty));
        (Addin, _launcher) = StartRevit(EmulatedAddin.RevitVersions[^1], ModelSize.Medium);
    }

    /// <summary>
    ///     An event that is raised when a new add-in replaces the previous one.
    /// </summary>
    public event EventHandler? Restarted;

    /// <summary>
    ///     An event that is raised when a document opens, closes, or becomes active, when Revit starts or stops processing the requests, and when the theme changes.
    /// </summary>
    public event EventHandler? RevitStateChanged;

    /// <summary>
    ///     An event that is raised when a document changes.
    /// </summary>
    public event EventHandler? DocumentChanged;

    /// <summary>
    ///     An event that is raised when the selection of a document changes.
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    ///     An event that is raised when RevitLookup starts to wait for a pick and when the pick ends.
    /// </summary>
    public event EventHandler? PickChanged;

    /// <summary>
    ///     An event that is raised when the installed files of RevitLookup change.
    /// </summary>
    public event EventHandler? InstalledProductChanged;

    /// <summary>
    ///     An event that is raised after the third failure of the window process within five minutes.
    /// </summary>
    public event EventHandler<DesktopFailedEventArgs>? Failed;

    /// <summary>
    ///     An event that is raised when the connection of the window process closes.
    /// </summary>
    public event EventHandler? WindowDisconnected;

    /// <summary>
    ///     Gets the emulated add-in.
    /// </summary>
    public EmulatedAddin Addin { get; private set; }

    /// <summary>
    ///     Gets the update of the emulated RevitLookup.
    /// </summary>
    public EmulatedUpdates Updates { get; }

    /// <summary>
    ///     Gets the identifier of the last started window process.
    /// </summary>
    public int? ProcessId => _launcher.ProcessId;

    /// <summary>
    ///     Gets a value indicating whether the window process is connected.
    /// </summary>
    public bool IsWindowOpen => _launcher.IsConnected;

    /// <summary>
    ///     Starts the same version of Revit again.
    /// </summary>
    /// <returns>A task that represents the asynchronous restart.</returns>
    public Task RestartAsync()
    {
        return RestartAsync(Addin.Revit.Session.RevitVersion);
    }

    /// <summary>
    ///     Starts Revit again and ends the window process.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>A task that represents the asynchronous restart.</returns>
    /// <remarks>The next Revit has the projects with their units and the settings of the previous one. A requested update installs between them.</remarks>
    public async Task RestartAsync(int revitVersion)
    {
        await Updates.RestartAsync(revitVersion);

        var previousRevit = Addin.Revit;
        Addin.Dispose();
        (Addin, _launcher) = StartRevit(revitVersion, modelSize: null);
        OpenDocuments(previousRevit.Session);
        Addin.Revit.Settings = previousRevit.Settings;

        Restarted?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Changes the theme of Revit and of the window.
    /// </summary>
    /// <param name="theme">The theme in the options of Revit.</param>
    /// <remarks>The change replaces the theme that a developer selected in the settings of the window.</remarks>
    public void ChangeTheme(ThemeOption theme)
    {
        _windowSettings.ResetTheme();
        Addin.Revit.Settings = Addin.Revit.Settings with { ThemeOption = theme };
    }

    /// <summary>
    ///     Ends the window process as a crash does.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task KillWindowAsync(CancellationToken cancellationToken)
    {
        return _launcher.KillProcessAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        Addin.Dispose();
        await Updates.DisposeAsync();
    }

    private void OpenDocuments(SampleSession previousSession)
    {
        foreach (var document in previousSession.Documents)
        {
            Addin.Revit.OpenDocument(document.Project).Units = document.Units;
        }

        if (Addin.Revit.Session.Documents.FirstOrDefault(document => document.Project == previousSession.ActiveDocument?.Project) is { } activeDocument)
        {
            Addin.Revit.ActivateDocument(activeDocument);
        }
    }

    private (EmulatedAddin Addin, DesktopLauncher Launcher) StartRevit(int revitVersion, ModelSize? modelSize)
    {
        var addin = new EmulatedAddin(revitVersion, modelSize, _timeProvider, _loggerFactory, Updates, AddWindowProcess);
        addin.Revit.StateChanged += (_, _) => Post(() => RevitStateChanged?.Invoke(this, EventArgs.Empty));
        addin.Revit.TransactionCommitted += (_, _) => Post(() => DocumentChanged?.Invoke(this, EventArgs.Empty));
        addin.Selection.Changed += (_, _) => Post(() => SelectionChanged?.Invoke(this, EventArgs.Empty));
        addin.Selection.PickChanged += (_, _) => Post(() => PickChanged?.Invoke(this, EventArgs.Empty));

        return (addin, addin.Services.GetRequiredService<DesktopLauncher>());
    }

    private void AddWindowProcess(IServiceCollection services)
    {
        services.AddSingleton(CreateLauncher);
        services.AddSingleton<IWindowProcess, WindowProcess>();
    }

    private DesktopLauncher CreateLauncher(IServiceProvider provider)
    {
        var contractsFactory = provider.GetRequiredService<AddinContractsFactory<Document>>();
        var launcher = new DesktopLauncher(_executablePath, CreateContracts, _timeProvider, _loggerFactory.CreateLogger<DesktopLauncher>())
        {
            EnvironmentVariables = new Dictionary<string, string> { [ProductFolderOptions.NameVariable] = _productFolderName }
        };

        launcher.Failed += (_, eventArgs) => Post(() => Failed?.Invoke(this, eventArgs));
        launcher.Disconnected += (_, _) => Post(() => WindowDisconnected?.Invoke(this, EventArgs.Empty));

        return launcher;

        AddinContracts CreateContracts()
        {
            _windowSettings.ResetTheme();

            return contractsFactory.CreateWindowContracts();
        }
    }

    private static void Post(Action raiseEvent)
    {
        // The first call of the dispatcher selects its thread. Revit starts on the thread pool before the application.
        if (Application.Current is not null)
        {
            Dispatcher.UIThread.Post(raiseEvent);
        }
    }

    /// <summary>
    ///     Represents the window process that a launcher starts.
    /// </summary>
    /// <param name="launcher">The launcher that starts the process and observes its connection.</param>
    private sealed class WindowProcess(DesktopLauncher launcher) : IWindowProcess
    {
        /// <inheritdoc />
        public Task<bool> StartAsync(CancellationToken cancellationToken)
        {
            return launcher.StartAsync(isRequestedByPerson: true, cancellationToken);
        }

        /// <inheritdoc />
        public void AllowForeground()
        {
            launcher.AllowForeground();
        }
    }
}

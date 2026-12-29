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

using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Desktop;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Updates.Releases;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;
using RevitLookup.Playground.Revit.Updates;

namespace RevitLookup.Playground.Revit.Desktop;

/// <summary>
///     Represents the emulated add-in together with its window process.
/// </summary>
internal sealed class DesktopSession : IDisposable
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

        Updates = new EmulatedUpdates(EmulatedAddin.RevitVersions[^1], releases, timeProvider, loggerFactory.CreateLogger<EmulatedUpdates>());
        Addin = CreateAddin(EmulatedAddin.RevitVersions[^1], ModelSize.Medium);
        _launcher = CreateLauncher();
    }

    /// <summary>
    ///     An event that is raised when a new add-in replaces the previous one.
    /// </summary>
    public event EventHandler? Restarted;

    /// <summary>
    ///     An event that is raised after the third failure of the window process within five minutes.
    /// </summary>
    /// <remarks>The thread pool raises the event.</remarks>
    public event EventHandler<DesktopFailedEventArgs>? Failed;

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
    ///     Starts Revit again and ends the window process.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <param name="modelSize">The size of the document.</param>
    /// <remarks>The next Revit has the delay, the times of the members, the theme, the units, and the rejection of the transactions of the previous one. A requested update installs between them.</remarks>
    public void Restart(int revitVersion, ModelSize modelSize)
    {
        _launcher.Dispose();

        var previousRevit = Addin.Revit;
        Addin.Dispose();
        Updates.Restart(revitVersion);
        Addin = CreateAddin(revitVersion, modelSize);
        Addin.Revit.Delay = previousRevit.Delay;
        Addin.Revit.Session.HasSlowMembers = previousRevit.Session.HasSlowMembers;
        Addin.Revit.Session.MemberDurations = previousRevit.Session.MemberDurations;
        Addin.Revit.ThemeOption = previousRevit.ThemeOption;
        Addin.Revit.SystemTheme = previousRevit.SystemTheme;
        Addin.Revit.Units = previousRevit.Units;
        Addin.Revit.Session.ShouldRejectTransactions = previousRevit.Session.ShouldRejectTransactions;
        Addin.Revit.Session.ShouldFailReading = previousRevit.Session.ShouldFailReading;
        Addin.Revit.ShouldFailDrawing = previousRevit.ShouldFailDrawing;
        _launcher = CreateLauncher();

        Restarted?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    ///     Changes the theme of Revit and of the window.
    /// </summary>
    /// <param name="theme">The theme in the options of Revit.</param>
    /// <remarks>The change replaces the theme that a developer selected in the settings of the window.</remarks>
    public void ChangeTheme(ThemeOption theme)
    {
        _windowSettings.FollowTheme();
        Addin.Revit.ThemeOption = theme;
    }

    /// <summary>
    ///     Opens objects in the window as a command on the ribbon does.
    /// </summary>
    /// <param name="values">The objects, or an empty collection for the last content of the window.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous open operation.
    ///     The task result is <see langword="true" /> if the window process received the request; otherwise, <see langword="false" />.
    /// </returns>
    public Task<bool> OpenWindowAsync(IReadOnlyCollection<object> values, CancellationToken cancellationToken)
    {
        return RequestWindowAsync(addin => addin.Session.RequestWindow(values), cancellationToken);
    }

    /// <summary>
    ///     Picks an object and opens it in the window as a command on the ribbon does.
    /// </summary>
    /// <param name="kind">The kind of the object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous open operation.
    ///     The task result is <see langword="true" /> if the window process is connected; otherwise, <see langword="false" />.
    /// </returns>
    /// <remarks>If the document has no object of the kind, the window process receives no request.</remarks>
    public Task<bool> OpenPickedObjectAsync(PickKind kind, CancellationToken cancellationToken)
    {
        return RequestWindowAsync(addin =>
        {
            if (addin.Selection.Pick(kind) is { } pickedObject)
            {
                addin.Session.RequestWindow([pickedObject]);
            }
        }, cancellationToken);
    }

    /// <summary>
    ///     Ends the window process as a crash does.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous crash.</returns>
    public Task CrashWindowAsync(CancellationToken cancellationToken)
    {
        return _launcher.KillProcessAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _launcher.Dispose();
        Addin.Dispose();
        Updates.Dispose();
    }

    private async Task<bool> RequestWindowAsync(Action<EmulatedAddin> request, CancellationToken cancellationToken)
    {
        var addin = Addin;
        if (!await _launcher.StartAsync(cancellationToken))
        {
            return false;
        }

        request(addin);

        return true;
    }

    private EmulatedAddin CreateAddin(int revitVersion, ModelSize modelSize)
    {
        return new EmulatedAddin(revitVersion, modelSize, _timeProvider, _loggerFactory.CreateLogger<EmulatedAddin>(), Updates);
    }

    private DesktopLauncher CreateLauncher()
    {
        var addin = Addin;
        var launcher = new DesktopLauncher(_executablePath, CreateContracts, _timeProvider, _loggerFactory.CreateLogger<DesktopLauncher>()) { ProductFolderName = _productFolderName };
        launcher.Failed += (_, eventArgs) => Failed?.Invoke(this, eventArgs);

        return launcher;

        AddinContracts CreateContracts()
        {
            // A new process reads its settings after it receives the contracts
            _windowSettings.FollowTheme();

            return addin.Contracts;
        }
    }
}

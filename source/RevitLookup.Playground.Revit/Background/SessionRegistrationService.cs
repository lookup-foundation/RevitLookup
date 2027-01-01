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

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RevitLookup.Ipc.Background;
using RevitLookup.Playground.Revit.Desktop;

namespace RevitLookup.Playground.Revit.Background;

/// <summary>
///     Registers the emulated Revit for the command line, as the add-in does.
/// </summary>
/// <param name="executablePath">The path of <c>RevitLookup.Cli</c>.</param>
/// <param name="productFolderName">The name of the product folder that the background process reads from its environment.</param>
/// <param name="session">The session that replaces the emulated Revit.</param>
/// <param name="timeProvider">The clock of the attempts and the failures.</param>
/// <param name="logger">The logger of the connections.</param>
internal sealed class SessionRegistrationService(string executablePath, string productFolderName, DesktopSession session, TimeProvider timeProvider, ILogger<SessionRegistrationService> logger) : IHostedService
{
    private SessionRegistration? _registration;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        session.Restarted += OnSessionRestarted;
        Register();

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        session.Restarted -= OnSessionRestarted;
        _registration?.Dispose();

        return Task.CompletedTask;
    }

    private void OnSessionRestarted(object? sender, EventArgs eventArgs)
    {
        Register();
    }

    private void Register()
    {
        _registration?.Dispose();

        var registration = new SessionRegistration(executablePath, productFolderName, session.Addin.Session, session.Addin.CreateCommandContracts, timeProvider, logger);
        _ = Task.Run(() => registration.RunAsync(CancellationToken.None));
        _registration = registration;
    }
}

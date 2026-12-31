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
using RevitLookup.Contracts.Updates;

namespace RevitLookup.Cli.Updates;

/// <summary>
///     Continues a requested installation at the start of the background process and ends the process after the start of the updater.
/// </summary>
/// <param name="updates">The update of RevitLookup.</param>
/// <param name="lifetime">The lifetime of the process.</param>
internal sealed class UpdateLifetimeService(UpdateService updates, IHostApplicationLifetime lifetime) : IHostedService
{
    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken)
    {
        updates.InstallationStarted.Register(lifetime.StopApplication);
        updates.Start();

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken)
    {
        return updates.StopAsync();
    }
}

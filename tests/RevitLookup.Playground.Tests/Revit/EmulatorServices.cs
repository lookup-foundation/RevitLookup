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
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.Updates;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Playground.Tests.Revit;

/// <summary>
///     Represents the services of the emulator and the emulated GitHub, without the background services.
/// </summary>
internal sealed class EmulatorServices : IAsyncDisposable
{
    private readonly ServiceProvider _services;

    private EmulatorServices(GitHubServer gitHub, ServiceProvider services)
    {
        GitHub = gitHub;
        _services = services;
    }

    /// <summary>
    ///     Gets the emulated GitHub.
    /// </summary>
    public GitHubServer GitHub { get; }

    /// <summary>
    ///     Starts the emulated GitHub and creates the services.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the start.</param>
    /// <returns>
    ///     A task that represents the asynchronous start.
    ///     The task result contains the services.
    /// </returns>
    public static async Task<EmulatorServices> StartAsync(CancellationToken cancellationToken)
    {
        var gitHub = await GitHubServer.StartAsync(cancellationToken);
        var builder = EmulatorHost.CreateBuilder([$"--{ProductFolderOptions.ConfigurationSectionName}:{nameof(ProductFolderOptions.Name)}=RevitLookup.Tests"]);
        builder.Services.AddEmulatedGitHub(gitHub.Address);

        return new EmulatorServices(gitHub, builder.Services.BuildServiceProvider());
    }

    /// <summary>
    ///     Finds a service.
    /// </summary>
    /// <typeparam name="TService">The type of the service.</typeparam>
    /// <returns>The service.</returns>
    public TService Get<TService>() where TService : class
    {
        return _services.GetRequiredService<TService>();
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _services.DisposeAsync();
        await GitHub.DisposeAsync();
    }
}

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

using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RevitLookup.Contracts.Folders;
using RevitLookup.Playground.Desktop;

namespace RevitLookup.Playground.Tests;

/// <summary>
///     Represents the services of the playground with a separate folder of the settings and the logs.
/// </summary>
internal sealed class TestPlayground : IAsyncDisposable
{
    private readonly ServiceProvider _services = PlaygroundHost.CreateBuilder([$"--ProductFolder:Name=RevitLookup.Playground.Tests.{Guid.NewGuid():N}"]).Services.BuildServiceProvider();

    /// <summary>
    ///     Gets the emulated add-in with its window process.
    /// </summary>
    public DesktopSession Session => GetService<DesktopSession>();

    /// <summary>
    ///     Gets the folder of the settings and the logs.
    /// </summary>
    public ProductFolderOptions ProductFolder => GetService<IOptions<ProductFolderOptions>>().Value;

    /// <summary>
    ///     Finds a service.
    /// </summary>
    /// <typeparam name="TService">The type of the service.</typeparam>
    /// <returns>The service.</returns>
    public TService GetService<TService>() where TService : class
    {
        return _services.GetRequiredService<TService>();
    }

    /// <summary>
    ///     Ends the window process and deletes its folders.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        string[] folders = [ProductFolder.RoamingDataPath, ProductFolder.LocalDataPath];
        using var process = FindProcess();

        await _services.DisposeAsync();
        if (process is not null)
        {
            await process.WaitForExitAsync();
        }

        foreach (var folder in folders.Where(Directory.Exists))
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private Process? FindProcess()
    {
        try
        {
            return Session.ProcessId is { } processId ? Process.GetProcessById(processId) : null;
        }
        catch (ArgumentException)
        {
            // The process already ended
            return null;
        }
    }
}

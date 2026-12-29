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
using Microsoft.Extensions.Options;
using RevitLookup.Contracts.Folders;
using RevitLookup.Contracts.Tests.Desktop;
using RevitLookup.Playground.Revit.Desktop;

namespace RevitLookup.Playground.Revit.Tests;

/// <summary>
///     Represents the services of the emulator with a separate folder of the settings and the logs.
/// </summary>
internal sealed class TestEmulator : IAsyncDisposable
{
    private readonly TestProductFolder _productFolder = new();
    private readonly ServiceProvider _services;

    /// <summary>
    ///     Initializes a new instance of the <see cref="TestEmulator" /> class.
    /// </summary>
    public TestEmulator()
    {
        _services = EmulatorHost.CreateBuilder([$"--ProductFolder:Name={_productFolder.Name}"]).Services.BuildServiceProvider();
    }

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
        using var process = TestProductFolder.FindProcess(Session.ProcessId);

        await _services.DisposeAsync();
        await _productFolder.DeleteAsync(process);
    }
}

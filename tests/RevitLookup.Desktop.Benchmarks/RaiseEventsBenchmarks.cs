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

using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.ControlPanel;
using RevitLookup.Playground.Revit.ControlPanel.Documents;
using RevitLookup.Playground.Revit.Desktop;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 4.00GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
// Other programs used the processor during the measurement
//
// | Method | EventCount | Mean      | Error     | StdDev    | Gen0     | Allocated |
// |------- |----------- |----------:|----------:|----------:|---------:|----------:|
// | Raise  | 1000       |  2.059 ms | 0.0247 ms | 0.0219 ms |  46.8750 |   2.59 MB |
// | Raise  | 10000      | 19.244 ms | 0.2918 ms | 0.2730 ms | 531.2500 |  25.68 MB |

/// <summary>
///     Measures the time in which the control panel of the emulated Revit raises random events.
/// </summary>
/// <remarks>The client receives all events and releases their arguments.</remarks>
[InProcess]
[MemoryDiagnoser]
public class RaiseEventsBenchmarks
{
    private DocumentsViewModel _documents = null!;
    private ServiceProvider _services = null!;

    /// <summary>
    ///     Gets or sets the number of the events.
    /// </summary>
    [Params(1_000, 10_000)]
    public int EventCount { get; set; }

    /// <summary>
    ///     Starts the emulated Revit without a window and records its events.
    /// </summary>
    [GlobalSetup]
    public async Task SubscribeAsync()
    {
        _services = EmulatorHost.CreateBuilder([$"--{ProductFolderOptions.ConfigurationSectionName}:{nameof(ProductFolderOptions.Name)}=RevitLookup.Benchmarks.{Guid.NewGuid():N}"]).Services.BuildServiceProvider();
        _documents = _services.GetRequiredService<ControlPanelViewModel>().Documents;
        _documents.EventCount = EventCount;

        var addin = _services.GetRequiredService<DesktopSession>().Addin;
        var contracts = addin.CreateCommandContracts();
        contracts.Events!.Raised += (_, recordedEvent) => contracts.Inspection!.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [recordedEvent.ObjectId] }, CancellationToken.None);
        await contracts.Events.SubscribeAsync(new SubscribeRequest { Names = [.. addin.Events.ArgumentTypes.Keys] }, CancellationToken.None);
    }

    /// <summary>
    ///     Closes the emulated Revit.
    /// </summary>
    [GlobalCleanup]
    public void Close()
    {
        _services.Dispose();
    }

    /// <summary>
    ///     Raises the events.
    /// </summary>
    [Benchmark]
    public void Raise()
    {
        _documents.RaiseEventsCommand.Execute(null);
    }
}

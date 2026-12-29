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
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings.Transfer;
using RevitLookup.Desktop.Tests.Settings.Transfer;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain  InvocationCount=1  UnrollFactor=1
// The files are on an NVMe drive with btrfs
//
// | Method  | Mean       | Error     | StdDev    | Allocated |
// |-------- |-----------:|----------:|----------:|----------:|
// | Convert | 212.827 us | 3.4117 us | 3.0244 us |  196792 B |
// | Copy    | 124.404 us | 1.9790 us | 2.1175 us |   53656 B |
// | Skip    |   1.685 us | 0.0342 us | 0.0819 us |         - |
//
// A frame of 60 Hz has 16.7 ms, and the slowest transfer takes 1.3 % of it

/// <summary>
///     Measures the time that the transfer of the settings adds to the start of the window process.
/// </summary>
[InProcess]
[MemoryDiagnoser]
public class TransferSettingsBenchmarks
{
    private const int RevitVersion = 2027;

    private readonly RevitSession _session = new();
    private WpfFolder _wpf = null!;

    /// <summary>
    ///     Reports the version of Revit as the handshake does.
    /// </summary>
    [GlobalSetup]
    public void Connect()
    {
        _session.Initialize(new InitializeResult
        {
            ProtocolVersion = "",
            ProductVersion = "",
            RevitVersion = $"{RevitVersion}",
            Language = "",
            Capabilities = [],
            Documents = []
        }, processId: null);
    }

    /// <summary>
    ///     Creates the settings of RevitLookup with WPF windows for the same version.
    /// </summary>
    [IterationSetup(Target = nameof(Convert))]
    public void AddWpfSettings()
    {
        _wpf = new WpfFolder();
        _wpf.AddSample(2026, RevitVersion);
    }

    /// <summary>
    ///     Creates the settings of an earlier version.
    /// </summary>
    [IterationSetup(Target = nameof(Copy))]
    public void AddEarlierSettings()
    {
        _wpf = new WpfFolder();
        _wpf.AddSample(2026, RevitVersion);
        Transfer();
        Directory.Move(Path.Combine(_wpf.Folders.RoamingPath, $"{RevitVersion}"), Path.Combine(_wpf.Folders.RoamingPath, $"{RevitVersion - 1}"));
        Directory.Delete(_wpf.Path, recursive: true);
    }

    /// <summary>
    ///     Creates the settings of the same version.
    /// </summary>
    [IterationSetup(Target = nameof(Skip))]
    public void AddSettings()
    {
        _wpf = new WpfFolder();
        Transfer();
    }

    /// <summary>
    ///     Deletes the settings.
    /// </summary>
    [IterationCleanup]
    public void DeleteSettings()
    {
        _wpf.Dispose();
    }

    /// <summary>
    ///     Runs the first start after RevitLookup with WPF windows.
    /// </summary>
    [Benchmark]
    public void Convert()
    {
        Transfer();
    }

    /// <summary>
    ///     Runs the first start of the next version of Revit.
    /// </summary>
    [Benchmark]
    public void Copy()
    {
        Transfer();
    }

    /// <summary>
    ///     Runs each other start.
    /// </summary>
    [Benchmark]
    public void Skip()
    {
        Transfer();
    }

    private void Transfer()
    {
        new SettingsTransfer(_wpf.Folders, _session, NullLogger<SettingsTransfer>.Instance).StartAsync(CancellationToken.None).GetAwaiter().GetResult();
    }
}

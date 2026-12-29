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

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Folders;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Profiler;
using RevitLookup.Desktop.Tests;
using RevitLookup.Playground;
using RevitLookup.Playground.Model.Elements;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
// Other programs used the processor during the measurement
//
// | Method | MemberCount | Mean     | Error     | StdDev    | Gen0    | Gen1    | Gen2    | Allocated |
// |------- |------------ |---------:|----------:|----------:|--------:|--------:|--------:|----------:|
// | Update | 100         | 1.692 ms | 0.0333 ms | 0.0311 ms | 70.3125 | 54.6875 | 46.8750 |   2.02 MB |
// | Update | 1000        | 1.683 ms | 0.0260 ms | 0.0230 ms | 50.7813 | 37.1094 | 25.3906 |   2.07 MB |

/// <summary>
///     Measures the time between a response of Revit and the next frame of the profiler.
/// </summary>
/// <remarks>The slowest member becomes the fastest one and returns, therefore each row of the table shows another member.</remarks>
[InProcess]
[MemoryDiagnoser]
public class UpdateProfilerBenchmarks
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "RevitLookup.Desktop.Benchmarks", Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _timeProvider = new();

    private IHost _host = null!;
    private SampleInspection _inspection = null!;
    private MemberRow _member = null!;
    private HeadlessUnitTestSession _session = null!;
    private MembersStep _step = null!;

    /// <summary>
    ///     Gets or sets the number of the members.
    /// </summary>
    [Params(100, 1_000)]
    public int MemberCount { get; set; }

    /// <summary>
    ///     Opens an object and its profiler.
    /// </summary>
    [GlobalSetup]
    public void OpenProfiler()
    {
        _session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApplication));
        _session.Dispatch(async () =>
        {
            _inspection = new SampleInspection(MemberCount);
            _host = CreateHost();
            await _host.StartAsync();

            var inspector = _host.Services.GetRequiredService<InspectorViewModel>();
            inspector.Open(["sample"]);
            _step = (MembersStep)inspector.CurrentStep!;

            while (_step.CanCancel || _step.EvaluatedMembers.Count < MemberCount)
            {
                _step.SetVisibleRange(..20);
                _timeProvider.Advance(InspectorViewModel.ReplacementDelay);
                ShowFrame();
            }

            new Window { Width = 1200, Height = 300, Content = new ProfilerView { DataContext = new ProfilerViewModel(inspector) } }.Show();
            ShowFrame();

            _member = _step.EvaluatedMembers[^1];

            return true;
        }, CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Closes the window process.
    /// </summary>
    [GlobalCleanup]
    public void Close()
    {
        _host.Dispose();
        _session.Dispose();

        if (Directory.Exists(_path))
        {
            Directory.Delete(_path, recursive: true);
        }
    }

    /// <summary>
    ///     Changes the time of a member and shows the next frame.
    /// </summary>
    /// <returns>A task that represents the asynchronous update.</returns>
    [Benchmark]
    public Task Update()
    {
        return _session.Dispatch(async () =>
        {
            _inspection.EvaluationMilliseconds = _inspection.EvaluationMilliseconds == 0 ? MemberCount : 0;
            _timeProvider.Advance(InspectorViewModel.ReplacementDelay);
            await _step.EvaluateAsync(_member, isInTransaction: false);
            ShowFrame();

            return true;
        }, CancellationToken.None);
    }

    private static void ShowFrame()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }

    private IHost CreateHost()
    {
        var addin = new EmulatedAddin(revitVersion: 2027, ModelSize.Empty, TimeProvider.System, NullLogger.Instance);
        var builder = DesktopHost.CreateBuilder(_ => Task.FromResult(addin.Connect()), Environments.Production);
        builder.Services.Replace(ServiceDescriptor.Singleton(new ProductFolders { RoamingPath = Path.Combine(_path, "Roaming"), LocalPath = Path.Combine(_path, "Local"), WpfPath = Path.Combine(_path, "Wpf") }));
        builder.Services.Replace(ServiceDescriptor.Singleton<IInspection>(_inspection));
        builder.Services.Replace(ServiceDescriptor.Singleton<TimeProvider>(_timeProvider));

        return builder.Build();
    }
}

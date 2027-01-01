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
using Avalonia.VisualTree;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Testing.Headless;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain  MaxIterationCount=20
// Other programs used the processor during the measurement
//
// | Method        | ObjectCount | Mean      | Error     | StdDev    | Gen0    | Gen1    | Gen2   | Allocated |
// |-------------- |------------ |----------:|----------:|----------:|--------:|--------:|-------:|----------:|
// | ScrollRows    | 5000        | 10.074 ms | 1.3047 ms | 1.5025 ms |       - |       - |      - |    3.6 MB |
// | ScrollColumns | 5000        |  3.020 ms | 0.2264 ms | 0.2607 ms | 23.4375 | 11.7188 | 3.9063 |   1.91 MB |
// | Sort          | 5000        | 13.857 ms | 0.6095 ms | 0.7019 ms | 62.5000 | 31.2500 |      - |   4.42 MB |
// | ScrollRows    | 300000      | 10.866 ms | 1.0318 ms | 1.1883 ms | 46.8750 | 15.6250 |      - |   3.63 MB |
// | ScrollColumns | 300000      |  2.378 ms | 0.2169 ms | 0.2411 ms | 19.5313 |  7.8125 |      - |   1.91 MB |
// | Sort          | 300000      | 54.981 ms | 2.3166 ms | 2.6678 ms |       - |       - |      - |  23.55 MB |

/// <summary>
///     Measures the time between an action in the table of a set and the next frame.
/// </summary>
/// <remarks>Revit returned the values of all objects before the measurement.</remarks>
[InProcess]
[MaxIterationCount(20)]
public class ObjectTableBenchmarks
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), "RevitLookup.Desktop.Benchmarks", Guid.NewGuid().ToString("N"));
    private readonly FakeTimeProvider _timeProvider = new();

    private int _actionCount;
    private IHost _host = null!;
    private RowOrder[] _orders = null!;
    private HeadlessUnitTestSession _session = null!;
    private ComparisonStep _step = null!;
    private DataGrid _table = null!;

    /// <summary>
    ///     Gets or sets the number of the objects in the set.
    /// </summary>
    [Params(5_000, 300_000)]
    public int ObjectCount { get; set; }

    /// <summary>
    ///     Opens the table with the values of all objects.
    /// </summary>
    [GlobalSetup]
    public void OpenTable()
    {
        _session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApplication));
        _session.Dispatch(async () =>
        {
            _host = SampleHost.Create(_path, new SampleObjects(), _timeProvider);
            await _host.StartAsync();

            var inspector = _host.Services.GetRequiredService<InspectorViewModel>();
            inspector.Comparison.Layout = ComparisonLayout.Table;
            inspector.Open([..Enumerable.Range(0, ObjectCount).Select(SampleObjects.CreateId)]);
            var view = new InspectorView { DataContext = inspector };
            new Window { Width = 1400, Height = 900, Content = view }.Show();

            while (inspector.CurrentStep is not ComparisonStep { Comparison.ReadCount: var readCount } || readCount < ObjectCount)
            {
                inspector.ReadAllCommand.Execute(null);
                _timeProvider.Advance(ContentDelays.Replacement);
                ShowFrame();
            }

            _step = (ComparisonStep)inspector.CurrentStep;
            _table = view.GetVisualDescendants().OfType<DataGrid>().Single();
            _orders = [..new[] { false, true }.Select(isDescending => new RowOrder(_step.Comparison.Members[SampleObjects.LengthIndex].Key, isDescending))];
            ShowFrame();

            return true;
        }, CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Closes the window process.
    /// </summary>
    [GlobalCleanup]
    public void Close()
    {
        _session.Dispatch(_host.Dispose, CancellationToken.None).GetAwaiter().GetResult();
        _session.Dispose();

        if (Directory.Exists(_path))
        {
            Directory.Delete(_path, recursive: true);
        }
    }

    /// <summary>
    ///     Scrolls the table by one page.
    /// </summary>
    /// <returns>A task that represents the asynchronous scrolling.</returns>
    [Benchmark]
    public Task ScrollRows()
    {
        return RunAsync(() => _table.ScrollIntoView(_step.Objects[_actionCount * 20 % ObjectCount], column: null));
    }

    /// <summary>
    ///     Shows the last columns or the first columns.
    /// </summary>
    /// <returns>A task that represents the asynchronous scrolling.</returns>
    [Benchmark]
    public Task ScrollColumns()
    {
        return RunAsync(() => _table.ScrollIntoView(item: null, _table.Columns[_actionCount % 2 == 0 ? 1 : ^1]));
    }

    /// <summary>
    ///     Sorts the objects by a number with a unit.
    /// </summary>
    /// <returns>A task that represents the asynchronous sorting.</returns>
    [Benchmark]
    public Task Sort()
    {
        return RunAsync(() => _step.Table.Sort(_orders[_actionCount % 2]));
    }

    private Task RunAsync(Action action)
    {
        return _session.Dispatch(() =>
        {
            _actionCount++;
            action();
            ShowFrame();

            return true;
        }, CancellationToken.None);
    }

    private static void ShowFrame()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }
}

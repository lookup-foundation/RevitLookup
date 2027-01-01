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

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;
using Avalonia.VisualTree;
using BenchmarkDotNet.Attributes;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Testing.Headless;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;

namespace RevitLookup.Desktop.Benchmarks;

using TreeDataGrid = global::TreeDataGrid.Controls.A.TreeDataGrid;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain  MaxIterationCount=20
//
// | Method               | HasStickyRows | Mean     | Error     | StdDev    | Gen0    | Gen1    | Allocated |
// |--------------------- |-------------- |---------:|----------:|----------:|--------:|--------:|----------:|
// | ScrollByWheel        | False         | 1.416 ms | 0.0185 ms | 0.0173 ms | 23.4375 | 15.6250 |   1.98 MB |
// | ScrollByPage         | False         | 1.991 ms | 0.0174 ms | 0.0154 ms | 27.3438 | 15.6250 |   2.16 MB |
// | ScrollToOutdatedRows | False         | 5.224 ms | 0.0623 ms | 0.0552 ms | 31.2500 |       - |   2.52 MB |
// | ScrollByWheel        | True          | 1.426 ms | 0.0112 ms | 0.0105 ms | 23.4375 |  9.7656 |   1.97 MB |
// | ScrollByPage         | True          | 2.186 ms | 0.0219 ms | 0.0205 ms | 27.3438 | 15.6250 |   2.17 MB |
// | ScrollToOutdatedRows | True          | 5.415 ms | 0.0686 ms | 0.0608 ms | 31.2500 |       - |   2.52 MB |

/// <summary>
///     Measures the time between a scroll of a tree with 373,461 rows and the next frame.
/// </summary>
[InProcess]
[MaxIterationCount(20)]
public class TreeBenchmarks
{
    /// <summary>
    ///     The distance of one step of the mouse wheel, from <c>ScrollContentPresenter</c> of Avalonia.
    /// </summary>
    private const double WheelStep = 50;

    /// <summary>
    ///     The number of the pages whose rows the tree has before the measurement.
    /// </summary>
    private const int PageCount = 20;

    private readonly string _path = Path.Combine(Path.GetTempPath(), "RevitLookup.Desktop.Benchmarks", Guid.NewGuid().ToString("N"));

    private int _actionCount;
    private EmulatedAddin _addin = null!;
    private ExplorerRow _branch = null!;
    private double _branchTop;
    private ExplorerViewModel _explorer = null!;
    private IHost _host = null!;
    private double _rowHeight;
    private IServiceScope _scope = null!;
    private HeadlessUnitTestSession _session = null!;
    private TreeDataGrid _tree = null!;

    /// <summary>
    ///     Gets or sets a value indicating whether the tree shows the parents of the first visible row at its top.
    /// </summary>
    [Params(false, true)]
    public bool HasStickyRows { get; set; }

    /// <summary>
    ///     Opens the tree, expands each branch, and loads the first pages of the longest one.
    /// </summary>
    [GlobalSetup]
    public void OpenTree()
    {
        _session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApplication));
        _session.Dispatch(async () =>
        {
            _addin = new EmulatedAddin(revitVersion: 2027, ModelSize.Large, TimeProvider.System, NullLoggerFactory.Instance);
            _host = SampleHost.Create(_path, _addin);
            await _host.StartAsync();

            _scope = _host.Services.CreateScope();
            _explorer = _scope.ServiceProvider.GetRequiredKeyedService<ExplorerViewModel>(Section.Model);
            var view = new ExplorerView { DataContext = _explorer };
            new Window { Width = 380, Height = 900, Content = view }.Show();
            _tree = view.GetVisualDescendants().OfType<TreeDataGrid>().Single();
            StickyRows.SetIsEnabled(_tree, HasStickyRows);
            ShowPages();

            while (_explorer.Tree.LoadedRows.FirstOrDefault(static row => row is { Content.HasChildren: true, TotalCount: null }) is { } branch)
            {
                ScrollTo(_explorer.Tree.ExpandParents([branch.Children[0]]));
                ShowPages();
            }

            _branch = _explorer.Tree.LoadedRows.Where(static row => row.TotalCount is not null).MaxBy(static row => row.TotalCount)!;

            for (var page = 0; page <= PageCount; page++)
            {
                ScrollTo(_explorer.Tree.ExpandParents([_branch.Children[page * ExplorerReader.PageSize]]));
                ShowPages();
            }

            _rowHeight = _tree.TryGetRow(_explorer.Tree.FindRowIndex(_branch.Children[PageCount * ExplorerReader.PageSize])!.Value)!.Bounds.Height;
            _branchTop = _explorer.Tree.FindRowIndex(_branch.Children[0])!.Value * _rowHeight;

            return true;
        }, CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Closes the window process.
    /// </summary>
    [GlobalCleanup]
    public void Close()
    {
        _session.Dispatch(_scope.Dispose, CancellationToken.None).GetAwaiter().GetResult();
        _host.Dispose();
        _addin.Dispose();
        _session.Dispose();

        if (Directory.Exists(_path))
        {
            Directory.Delete(_path, recursive: true);
        }
    }

    /// <summary>
    ///     Scrolls by one step of the mouse wheel.
    /// </summary>
    /// <returns>A task that represents the asynchronous scrolling.</returns>
    [Benchmark]
    public Task ScrollByWheel()
    {
        return RunAsync(() =>
        {
            Scroll(WheelStep);
            ShowFrame();
        });
    }

    /// <summary>
    ///     Scrolls by the height of the tree, and each visible row changes.
    /// </summary>
    /// <returns>A task that represents the asynchronous scrolling.</returns>
    [Benchmark]
    public Task ScrollByPage()
    {
        return RunAsync(() =>
        {
            Scroll(_tree.Scroll!.Viewport.Height);
            ShowFrame();
        });
    }

    /// <summary>
    ///     Scrolls to rows whose content is outdated and waits until the tree shows the content that Revit returned.
    /// </summary>
    /// <returns>A task that represents the asynchronous scrolling.</returns>
    [Benchmark]
    public Task ScrollToOutdatedRows()
    {
        return RunAsync(() =>
        {
            var start = _actionCount % PageCount * ExplorerReader.PageSize;

            foreach (var row in _branch.Children.AsSpan(start, ExplorerReader.PageSize))
            {
                row.IsOutdated = true;
            }

            _tree.Scroll!.Offset = new Vector(0, _branchTop + start * _rowHeight);
            ShowPages();
        });
    }

    private Task RunAsync(Action action)
    {
        return _session.Dispatch(() =>
        {
            _actionCount++;
            action();

            return true;
        }, CancellationToken.None);
    }

    private void Scroll(double distance)
    {
        _tree.Scroll!.Offset = new Vector(0, _branchTop + _actionCount * distance % (PageCount * ExplorerReader.PageSize * _rowHeight));
    }

    private void ScrollTo(int rowIndex)
    {
        ShowFrame();
        _tree.RowsPresenter!.BringIntoView(rowIndex);
    }

    /// <summary>
    ///     Shows frames until each visible row has its content.
    /// </summary>
    private void ShowPages()
    {
        do
        {
            ShowFrame();
        } while (!_explorer.Tree.HasFirstLevel || _explorer.Tree.FindPendingRow() is not null || _explorer.Loader.IsLoadingPages);
    }

    private static void ShowFrame()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
    }
}

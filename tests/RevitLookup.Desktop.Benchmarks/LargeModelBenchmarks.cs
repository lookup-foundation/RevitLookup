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
using RevitLookup.Contracts.Tree;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.Tree;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 5.29GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
//
// | Method       | Mean          | Error       | StdDev      | Gen0      | Gen1      | Gen2     | Allocated   |
// |------------- |--------------:|------------:|------------:|----------:|----------:|---------:|------------:|
// | OpenDocument | 24,004.195 us | 468.7270 us | 795.9341 us | 1062.5000 | 1031.2500 | 531.2500 | 46222.14 KB |
// | CreateTree   | 36,723.918 us | 458.3146 us | 428.7077 us | 1285.7143 |  928.5714 | 571.4286 |  53501.6 KB |
// | ReadRows     |      3.803 us |   0.0547 us |   0.0512 us |    0.1106 |         - |        - |     5.45 KB |
// | OpenElements |     32.056 us |   0.1612 us |   0.1508 us |    0.5469 |         - |        - |    27.62 KB |

/// <summary>
///     Measures the time and the memory of the emulated Revit with the model of 300,000 elements.
/// </summary>
[InProcess]
[MemoryDiagnoser]
public class LargeModelBenchmarks
{
    /// <summary>
    ///     The number of the elements that a page of the tree contains.
    /// </summary>
    private const int ElementCount = 100;

    private EmulatedAddin _addin = null!;
    private SampleSession _session = null!;

    /// <summary>
    ///     Opens the model for the benchmarks that read it.
    /// </summary>
    [GlobalSetup]
    public void OpenModel()
    {
        _addin = new EmulatedAddin(2027, ModelSize.Large, TimeProvider.System, NullLogger.Instance);
        _session = _addin.Revit.Session;
        _session.HasSlowMembers = false;
    }

    /// <summary>
    ///     Closes the emulated Revit.
    /// </summary>
    [GlobalCleanup]
    public void Close()
    {
        _addin.Dispose();
    }

    /// <summary>
    ///     Opens the model.
    /// </summary>
    /// <returns>The number of the elements.</returns>
    [Benchmark]
    public int OpenDocument()
    {
        return new SampleSession(2027, ModelSize.Large).Document!.GetElements("Walls").Count;
    }

    /// <summary>
    ///     Creates the rows of the tree.
    /// </summary>
    /// <returns>The number of the documents.</returns>
    [Benchmark]
    public int CreateTree()
    {
        return _addin.Revit.Run(() => new ModelTree(_session, _addin.EntryPoints.Root, TreeGrouping.Category).Documents.Count);
    }

    /// <summary>
    ///     Reads the rows of the doors that the window shows.
    /// </summary>
    /// <returns>The number of the characters in the rows.</returns>
    [Benchmark]
    public int ReadRows()
    {
        return _session.Document!.GetElements("Doors").Take(ElementCount).Sum(static door => door.Title.Length + door.Description.Length);
    }

    /// <summary>
    ///     Reads the parameters, the location, and the geometry of walls for the first time.
    /// </summary>
    /// <returns>The number of the parameters.</returns>
    [Benchmark(OperationsPerInvoke = ElementCount)]
    public int OpenElements()
    {
        var document = _session.Document!;
        var category = document.GetElements("Walls")[0].Category;

        return Enumerable.Range(0, ElementCount).Sum(index =>
        {
            var wall = new SampleWall(document, category, index, index);

            return wall.Parameters.Count + (wall.Object.Location is null ? 0 : 1) + (wall.Object.get_BoundingBox(null) is null ? 0 : 1);
        });
    }
}

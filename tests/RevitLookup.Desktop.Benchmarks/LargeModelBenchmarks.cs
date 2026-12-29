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
using RevitLookup.Contracts.Tree;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using RevitLookup.Playground.Revit.RevitApi;
using RevitLookup.Playground.Revit.Tree;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 3.89GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
//
// | Method       | Mean          | Error       | StdDev      | Gen0      | Gen1      | Gen2     | Allocated   |
// |------------- |--------------:|------------:|------------:|----------:|----------:|---------:|------------:|
// | OpenDocument | 35,511.549 us | 707.2282 us | 968.0621 us | 1600.0000 | 1533.3333 | 600.0000 | 70237.97 KB |
// | CreateTree   | 39,721.806 us | 167.6842 us | 140.0239 us | 1000.0000 |  615.3846 | 307.6923 | 53029.97 KB |
// | ReadRows     |      1.751 us |   0.0023 us |   0.0021 us |    0.0629 |         - |        - |      3.1 KB |
// | OpenElements |     28.712 us |   0.0481 us |   0.0450 us |    0.5859 |         - |        - |    28.87 KB |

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

    private ApiCatalog _catalog = null!;
    private SampleSession _session = null!;

    /// <summary>
    ///     Opens the model for the benchmarks that read it.
    /// </summary>
    [GlobalSetup]
    public void OpenModel()
    {
        _catalog = new ApiCatalog(2027);
        _session = new SampleSession(2027, ModelSize.Large, _catalog);
    }

    /// <summary>
    ///     Opens the model.
    /// </summary>
    /// <returns>The number of the elements.</returns>
    [Benchmark]
    public int OpenDocument()
    {
        return new SampleSession(2027, ModelSize.Large, _catalog).Document!.GetElements("Walls").Count;
    }

    /// <summary>
    ///     Creates the rows of the tree.
    /// </summary>
    /// <returns>The number of the documents.</returns>
    [Benchmark]
    public int CreateTree()
    {
        return new ModelTree(_session, TreeGrouping.Category).Documents.Count;
    }

    /// <summary>
    ///     Reads the rows of the doors that the window shows.
    /// </summary>
    /// <returns>The number of the characters in the rows.</returns>
    [Benchmark]
    public int ReadRows()
    {
        return _session.Document!.GetElements("Doors").Take(ElementCount).Sum(static door => door.Title.Length + door.Description.Length + (door.PreviewKind is null ? 0 : 1));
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

            return wall.Parameters.Count + (wall.FindValue("Location") is null ? 0 : 1) + (wall.FindValue("BoundingBox") is null ? 0 : 1);
        });
    }
}

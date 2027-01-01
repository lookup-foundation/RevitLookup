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
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Sessions;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 4.21GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
//
// | Method       | Mean           | Error         | StdDev        | Gen0      | Gen1      | Gen2     | Allocated    |
// |------------- |---------------:|--------------:|--------------:|----------:|----------:|---------:|-------------:|
// | OpenDocument |  20,831.277 us |   235.3154 us |   220.1142 us | 1062.5000 | 1031.2500 | 531.2500 |  46222.53 KB |
// | CreateTree   | 129,913.578 us | 2,156.5531 us | 1,911.7282 us | 2000.0000 | 1000.0000 |        - | 153179.55 KB |
// | ReadRows     |       2.964 us |     0.0172 us |     0.0161 us |    0.1106 |         - |        - |      5.45 KB |
// | OpenElements |      31.831 us |     0.1311 us |     0.1226 us |    0.5469 |         - |        - |     27.62 KB |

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
        _addin = new EmulatedAddin(2027, ModelSize.Large, TimeProvider.System, NullLoggerFactory.Instance);
        _session = _addin.Revit.Session;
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
        return new SampleSession(2027).OpenDocument(ModelSize.Large).GetElements("Walls").Count;
    }

    /// <summary>
    ///     Reads and groups all elements for the first request of a client.
    /// </summary>
    /// <returns>The rows of the document.</returns>
    [Benchmark]
    public async Task<TreeRows> CreateTree()
    {
        var tree = _addin.CreateCommandContracts().Tree!;
        var roots = await tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, CancellationToken.None);

        return await tree.GetChildrenAsync(new GetChildrenRequest { RowId = roots.Rows[0].RowId, Skip = 0, Take = ElementCount }, CancellationToken.None);
    }

    /// <summary>
    ///     Reads the rows of the doors that the window shows.
    /// </summary>
    /// <returns>The number of the characters in the rows.</returns>
    [Benchmark]
    public int ReadRows()
    {
        return _session.ActiveDocument!.GetElements("Doors").Take(ElementCount).Sum(static door => door.Title.Length + door.Description.Length);
    }

    /// <summary>
    ///     Reads the parameters, the location, and the geometry of walls for the first time.
    /// </summary>
    /// <returns>The number of the parameters.</returns>
    [Benchmark(OperationsPerInvoke = ElementCount)]
    public int OpenElements()
    {
        var document = _session.ActiveDocument!;
        var category = document.GetElements("Walls")[0].Category;

        return Enumerable.Range(0, ElementCount).Sum(index =>
        {
            var wall = new SampleWall(document, category, index, index);

            return wall.Parameters.Count + (wall.Object.Location is null ? 0 : 1) + (wall.Object.get_BoundingBox(null) is null ? 0 : 1);
        });
    }
}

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
using RevitLookup.Inspection.Objects;
using RevitLookup.Threading;
using RevitLookup.Tree;

namespace RevitLookup.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
//
// | Method       | Mean         | Error      | StdDev     | Gen0     | Gen1     | Gen2     | Allocated   |
// |------------- |-------------:|-----------:|-----------:|---------:|---------:|---------:|------------:|
// | OpenTree     | 47,399.93 us | 510.342 us | 477.374 us | 818.1818 | 727.2727 | 454.5455 | 45296.43 KB |
// | GroupByLevel | 24,877.60 us | 133.762 us | 118.577 us | 156.2500 |  62.5000 |        - |  8881.78 KB |
// | FindName     | 37,731.71 us | 125.049 us | 116.971 us | 142.8571 |  71.4286 |        - |  8679.77 KB |
// | ReadPart     |     14.82 us |   0.102 us |   0.091 us |   1.0071 |   0.0916 |        - |    49.45 KB |

/// <summary>
///     Measures the grouping and the search of 300,000 elements without the calls of the Revit API.
/// </summary>
/// <remarks>The tree reuses its groups and its last result. A change of one element before a request removes both.</remarks>
[InProcess]
[MemoryDiagnoser]
public class ReadTreeBenchmarks
{
    private const int ElementCount = 300_000;

    private readonly SampleDocument _document = SampleElements.CreateDocument(ElementCount);
    private readonly RevitQueue _queue = new(new ImmediateRevitThread(), TimeProvider.System);
    private SampleElements _elements = null!;
    private OpenObjects<SampleDocument> _objects = null!;
    private RevitTree<SampleDocument> _tree = null!;
    private string _typeRowId = null!;

    /// <summary>
    ///     Reads the elements and finds the row of a type.
    /// </summary>
    [GlobalSetup]
    public async Task ReadAsync()
    {
        _elements = new SampleElements(_document);
        _objects = new OpenObjects<SampleDocument>(_queue, new SampleModel(_document));
        _tree = CreateTree();

        var categories = await _tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, CancellationToken.None);
        var types = await _tree.GetChildrenAsync(new GetChildrenRequest { RowId = categories.Rows[0].RowId, Skip = 0, Take = 1 }, CancellationToken.None);
        _typeRowId = types.Rows[0].RowId;
    }

    /// <summary>
    ///     Releases the tree.
    /// </summary>
    [GlobalCleanup]
    public void Release()
    {
        _tree.Dispose();
        _objects.Dispose();
        _queue.Dispose();
    }

    /// <summary>
    ///     Reads and groups all elements for the first request of a client.
    /// </summary>
    [Benchmark]
    public async Task<TreeRows> OpenTree()
    {
        using var tree = CreateTree();

        return await ReleaseAsync(tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, CancellationToken.None));
    }

    /// <summary>
    ///     Groups all elements by level after a change of one element.
    /// </summary>
    [Benchmark]
    public Task<TreeRows> GroupByLevel()
    {
        _elements.Change(SampleElements.FirstInstanceId);

        return ReleaseAsync(_tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Level }, CancellationToken.None));
    }

    /// <summary>
    ///     Finds a part of a name after a change of one element.
    /// </summary>
    [Benchmark]
    public Task<TreeRows> FindName()
    {
        _elements.Change(SampleElements.FirstInstanceId);

        return ReleaseAsync(_tree.FindAsync(new FindRowsRequest { Text = "type 42", Skip = 0, Take = 100 }, CancellationToken.None));
    }

    /// <summary>
    ///     Reads 100 elements of one type.
    /// </summary>
    [Benchmark]
    public Task<TreeRows> ReadPart()
    {
        return ReleaseAsync(_tree.GetChildrenAsync(new GetChildrenRequest { RowId = _typeRowId, Skip = 100, Take = 100 }, CancellationToken.None));
    }

    /// <summary>
    ///     Releases the objects of a response.
    /// </summary>
    private async Task<TreeRows> ReleaseAsync(Task<TreeRows> response)
    {
        var rows = await response;
        _objects.Registry.Release(rows.Rows.Select(static row => row.ObjectId).OfType<string>());

        return rows;
    }

    private RevitTree<SampleDocument> CreateTree()
    {
        return new RevitTree<SampleDocument>(_objects, _elements, new SampleEntryPoints());
    }
}

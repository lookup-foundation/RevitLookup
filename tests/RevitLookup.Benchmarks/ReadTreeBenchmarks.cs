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
// | Method       | Mean          | Error         | StdDev        | Gen0     | Gen1     | Gen2     | Allocated   |
// |------------- |--------------:|--------------:|--------------:|---------:|---------:|---------:|------------:|
// | OpenTree     | 50,514.120 us |   432.1373 us |   404.2215 us | 818.1818 | 727.2727 | 454.5455 | 45300.38 KB |
// | OpenBranch   | 55,397.231 us | 1,076.2897 us | 1,675.6536 us | 818.1818 | 727.2727 | 454.5455 | 45293.73 KB |
// | FindBranch   |      1.534 us |     0.0101 us |     0.0095 us |   0.0687 |        - |        - |     3.45 KB |
// | GroupByLevel | 25,283.925 us |   289.1164 us |   270.4397 us | 156.2500 |  62.5000 |        - |  8883.88 KB |
// | FindName     | 42,850.885 us |   850.5523 us | 1,349.0661 us | 153.8462 |  76.9231 |        - |  8697.85 KB |
// | ReadPart     |     19.004 us |     0.3787 us |     0.3162 us |   1.3123 |   0.1221 |        - |    65.13 KB |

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
    private string _elementId = null!;
    private OpenObjects<SampleDocument> _objects = null!;
    private RevitTree<SampleDocument> _tree = null!;
    private string _typeRowId = null!;

    /// <summary>
    ///     Reads the elements and opens the last element of a type.
    /// </summary>
    [GlobalSetup]
    public async Task ReadAsync()
    {
        _elements = new SampleElements(_document);
        _objects = new OpenObjects<SampleDocument>(_queue, new SampleModel(_document));
        _tree = CreateTree();

        var categories = await ReadGroupsAsync(_tree, TreeGrouping.Category);
        var types = await _tree.GetChildrenAsync(new GetChildrenRequest { RowId = categories.Rows[0].RowId, Skip = 0, Take = 1 }, CancellationToken.None);
        _typeRowId = types.Rows[0].RowId;
        var elements = await _tree.GetChildrenAsync(new GetChildrenRequest { RowId = _typeRowId, Skip = types.Rows[0].ChildCount - 1, Take = 1 }, CancellationToken.None);
        _elementId = elements.Rows[0].ObjectId!;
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

        return await ReadGroupsAsync(tree, TreeGrouping.Category);
    }

    /// <summary>
    ///     Reads and groups all elements for the row of an element before another request of a client.
    /// </summary>
    [Benchmark]
    public async Task<GetBranchResult> OpenBranch()
    {
        using var tree = CreateTree();

        return await tree.GetBranchAsync(new GetBranchRequest { ObjectId = _elementId, Grouping = TreeGrouping.Category }, CancellationToken.None);
    }

    /// <summary>
    ///     Finds the row of the last element of a type in the open tree.
    /// </summary>
    [Benchmark]
    public Task<GetBranchResult> FindBranch()
    {
        return _tree.GetBranchAsync(new GetBranchRequest { ObjectId = _elementId, Grouping = TreeGrouping.Category }, CancellationToken.None);
    }

    /// <summary>
    ///     Groups all elements by level after a change of one element.
    /// </summary>
    [Benchmark]
    public Task<TreeRows> GroupByLevel()
    {
        _elements.Change(SampleElements.FirstInstanceId);

        return ReadGroupsAsync(_tree, TreeGrouping.Level);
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
    ///     Reads the rows of the document and of its groups.
    /// </summary>
    private async Task<TreeRows> ReadGroupsAsync(RevitTree<SampleDocument> tree, TreeGrouping grouping)
    {
        var roots = await ReleaseAsync(tree.GetRootsAsync(new GetRootsRequest { Grouping = grouping }, CancellationToken.None));

        return await ReleaseAsync(tree.GetChildrenAsync(new GetChildrenRequest { RowId = roots.Rows[0].RowId, Skip = 0, Take = 100 }, CancellationToken.None));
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

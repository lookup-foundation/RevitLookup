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
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Tree;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Backend.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 5.29GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
//
// | Method       | Mean           | Error         | StdDev        | Gen0      | Gen1      | Gen2     | Allocated    |
// |------------- |---------------:|--------------:|--------------:|----------:|----------:|---------:|-------------:|
// | OpenTree     |  47,675.006 us |   740.5908 us |   692.7491 us |  700.0000 |  600.0000 | 400.0000 |  45299.41 KB |
// | OpenBranch   |  49,797.047 us |   666.8971 us |   623.8159 us |  700.0000 |  600.0000 | 400.0000 |  45293.98 KB |
// | FindBranch   |       1.699 us |     0.0078 us |     0.0073 us |    0.0782 |         - |        - |      3.85 KB |
// | FindBranches |     645.409 us |     4.7826 us |     4.4737 us |   29.2969 |   10.7422 |        - |   1476.74 KB |
// | GroupByLevel |  26,635.712 us |    93.7311 us |    87.6761 us |  156.2500 |   62.5000 |        - |   8884.17 KB |
// | FindName     |  41,661.918 us |   137.3985 us |   121.8002 us |  166.6667 |   83.3333 |        - |   8701.91 KB |
// | ReadPart     |      20.051 us |     0.1105 us |     0.0980 us |    1.4038 |    0.1526 |        - |     69.17 KB |
// | ReadSequence | 127,882.613 us | 1,461.3448 us | 1,220.2891 us | 3250.0000 | 2750.0000 | 500.0000 | 162458.58 KB |

/// <summary>
///     Measures the grouping, the search, and the list of 300,000 elements without the calls of the Revit API.
/// </summary>
/// <remarks>The tree reuses its groups and its last result. A change of one element before a request removes both.</remarks>
[InProcess]
[MemoryDiagnoser]
public class ReadTreeBenchmarks
{
    private const int ElementCount = 300_000;

    private readonly SampleDocument _document = SampleElements.CreateDocument(ElementCount);
    private IServiceScope _connection = null!;
    private SampleElements _elements = null!;
    private string _elementId = null!;
    private IReadOnlyList<string> _elementIds = null!;
    private IInspection _inspection = null!;
    private ObjectRegistry<SampleDocument> _registry = null!;
    private string _sequenceId = null!;
    private ServiceProvider _services = null!;
    private TreeService<SampleDocument> _tree = null!;
    private string _typeRowId = null!;

    /// <summary>
    ///     Reads the elements and opens the last element and the first 1,000 elements of a type.
    /// </summary>
    [GlobalSetup]
    public async Task ReadAsync()
    {
        _services = new ServiceCollection().AddSampleRevit(_document).AddBackend<SampleDocument>().BuildServiceProvider();
        _elements = (SampleElements)_services.GetRequiredService<IRevitElements<SampleDocument>>();
        _connection = _services.CreateScope();
        _registry = _connection.ServiceProvider.GetRequiredService<ObjectRegistry<SampleDocument>>();
        _tree = CreateTree();

        var categories = await ReadGroupsAsync(_tree, TreeGrouping.Category);
        var types = await _tree.GetChildrenAsync(new GetChildrenRequest { RowId = categories.Rows[0].RowId, Skip = 0, Take = 1 }, CancellationToken.None);
        _typeRowId = types.Rows[0].RowId;
        var elements = await _tree.GetChildrenAsync(new GetChildrenRequest { RowId = _typeRowId, Skip = types.Rows[0].ChildCount!.Value - 1, Take = 1 }, CancellationToken.None);
        _elementId = elements.Rows[0].ObjectId!;
        elements = await _tree.GetChildrenAsync(new GetChildrenRequest { RowId = _typeRowId, Skip = 0, Take = 1_000 }, CancellationToken.None);
        _elementIds = [..elements.Rows.Select(static row => row.ObjectId!)];

        _inspection = _connection.ServiceProvider.GetRequiredService<IInspection>();
        _sequenceId = _registry.Add(new InspectedSource<SampleDocument>(_document.Elements.Select(static element => element), _document, "Elements"));
        await ReadSequence();
    }

    /// <summary>
    ///     Releases the tree.
    /// </summary>
    [GlobalCleanup]
    public void Release()
    {
        _tree.Dispose();
        _connection.Dispose();
        _services.Dispose();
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
    public async Task<GetBranchesResult> OpenBranch()
    {
        using var tree = CreateTree();

        return await tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = [_elementId], Grouping = TreeGrouping.Category }, CancellationToken.None);
    }

    /// <summary>
    ///     Finds the row of the last element of a type in the open tree.
    /// </summary>
    [Benchmark]
    public Task<GetBranchesResult> FindBranch()
    {
        return _tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = [_elementId], Grouping = TreeGrouping.Category }, CancellationToken.None);
    }

    /// <summary>
    ///     Finds the rows of 1,000 elements of a type in the open tree.
    /// </summary>
    [Benchmark]
    public Task<GetBranchesResult> FindBranches()
    {
        return _tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = _elementIds, Grouping = TreeGrouping.Category }, CancellationToken.None);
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
    ///     Reads all elements again from a sequence that is no <see cref="System.Collections.ICollection" />, as a refresh of a <c>FilteredElementCollector</c> does.
    /// </summary>
    [Benchmark]
    public async Task<int> ReadSequence()
    {
        var items = await _inspection.GetItemsAsync(new GetItemsRequest { ObjectId = _sequenceId }, CancellationToken.None);
        _registry.Release(items.ObjectIds);

        return items.ObjectIds.Count;
    }

    /// <summary>
    ///     Reads the rows of the document and of its groups.
    /// </summary>
    private async Task<TreeRows> ReadGroupsAsync(TreeService<SampleDocument> tree, TreeGrouping grouping)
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
        _registry.Release(rows.Rows.Select(static row => row.ObjectId).OfType<string>());

        return rows;
    }

    private TreeService<SampleDocument> CreateTree()
    {
        return ActivatorUtilities.CreateInstance<TreeService<SampleDocument>>(_connection.ServiceProvider);
    }
}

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
using RevitLookup.Backend;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Tree;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
//
// | Method       | Mean           | Error         | StdDev        | Gen0      | Gen1      | Gen2     | Allocated    |
// |------------- |---------------:|--------------:|--------------:|----------:|----------:|---------:|-------------:|
// | OpenTree     |  51,775.905 us |   769.2383 us |   719.5460 us |  700.0000 |  600.0000 | 400.0000 |  45303.53 KB |
// | OpenBranch   |  51,700.546 us |   759.7644 us |   710.6841 us |  700.0000 |  600.0000 | 400.0000 |  45294.51 KB |
// | FindBranch   |       2.275 us |     0.0103 us |     0.0092 us |    0.0839 |         - |        - |      4.12 KB |
// | FindBranches |     797.583 us |     5.3366 us |     4.9918 us |   28.3203 |    9.7656 |        - |   1435.03 KB |
// | GroupByLevel |  29,218.540 us |   136.1494 us |   127.3542 us |  156.2500 |   62.5000 |        - |   8886.69 KB |
// | FindName     |  45,395.204 us |   152.7774 us |   142.9080 us |   90.9091 |         - |        - |    8717.6 KB |
// | ReadPart     |      22.415 us |     0.1167 us |     0.1034 us |    1.6174 |    0.1831 |        - |     80.37 KB |
// | ReadSequence | 168,110.144 us | 1,431.0467 us | 1,338.6020 us | 4000.0000 | 3750.0000 | 500.0000 | 195264.64 KB |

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

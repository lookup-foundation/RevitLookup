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
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Shares;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Items;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain  MaxIterationCount=20
// Other programs used the processor during the measurement
//
// | Method       | ObjectCount |           Mean |         Error |        StdDev |       Gen0 |       Gen1 |      Gen2 |     Allocated |
// |------------- |------------ |---------------:|--------------:|--------------:|-----------:|-----------:|----------:|--------------:|
// | AddObjects   | 5000        |    42,511.0 us |     269.75 us |     252.33 us |  1166.6667 |  1000.0000 |  250.0000 |   52316.96 KB |
// | CreateGroups | 5000        |     1,576.7 us |       3.19 us |       2.83 us |    60.5469 |     9.7656 |         - |    2987.34 KB |
// | CreateSubset | 5000        |     2,726.1 us |      20.13 us |      16.81 us |   234.3750 |   175.7813 |  125.0000 |    8101.67 KB |
// | SortObjects  | 5000        |       123.4 us |       1.07 us |       0.95 us |     2.1973 |          - |         - |     118.84 KB |
// | AddObjects   | 300000      | 4,169,650.7 us | 137,096.77 us | 157,880.84 us | 51000.0000 | 50000.0000 | 1000.0000 | 2880943.77 KB |
// | CreateGroups | 300000      |    88,691.3 us |     277.87 us |     259.92 us |          - |          - |         - |   83652.05 KB |
// | CreateSubset | 300000      |   229,372.5 us |   6,198.63 us |   6,632.47 us |  1666.6667 |  1333.3333 |  333.3333 |   368127.9 KB |
// | SortObjects  | 300000      |    19,107.6 us |      86.50 us |      80.92 us |          - |          - |         - |    7033.03 KB |

/// <summary>
///     Measures the time and the memory of the shares of the values of a set.
/// </summary>
[InProcess]
[MemoryDiagnoser]
[MaxIterationCount(20)]
public class ComparisonBenchmarks
{
    private readonly SampleObjects _objects = new();

    private ObjectComparison _comparison = null!;
    private RowOrder _order = null!;
    private ItemRow[] _rows = null!;

    /// <summary>
    ///     Gets or sets the number of the objects in the set.
    /// </summary>
    [Params(5_000, 300_000)]
    public int ObjectCount { get; set; }

    /// <summary>
    ///     Reads the set for the benchmarks that use its values.
    /// </summary>
    [GlobalSetup]
    public void ReadSet()
    {
        _comparison = CreateComparison();
        _order = new RowOrder(_comparison.Members[SampleObjects.LengthIndex].Key, IsDescending: false);
        _rows = [..Enumerable.Range(0, ObjectCount).Select(index => new ItemRow(index, SampleObjects.CreateId(index), content: null, (_, _) => { }))];
    }

    /// <summary>
    ///     Adds the values of all objects.
    /// </summary>
    /// <returns>The number of the different values.</returns>
    /// <remarks>The result also contains the creation of 10 values for each object.</remarks>
    [Benchmark]
    public int AddObjects()
    {
        return CreateComparison().Members.Sum(member => member.Shares.Count);
    }

    /// <summary>
    ///     Creates the columns of the charts and the most frequent values of all members.
    /// </summary>
    /// <returns>The number of the columns and of the values.</returns>
    [Benchmark]
    public int CreateGroups()
    {
        return _comparison.Members.Select(member => new Distribution(member, decimalDigitCount: null)).Sum(distribution => distribution.HasRanges ? distribution.GetRanges().Count : distribution.GetFrequentValues(ComparedRow.VisibleShareCount).All.Count);
    }

    /// <summary>
    ///     Selects a half of the objects.
    /// </summary>
    /// <returns>The number of the objects.</returns>
    [Benchmark]
    public int CreateSubset()
    {
        return _comparison.CreateSubset([..Enumerable.Range(0, ObjectCount / 2).Select(index => index * 2)]).ReadCount;
    }

    /// <summary>
    ///     Sorts the objects by a number with a unit.
    /// </summary>
    /// <returns>The number of the objects.</returns>
    [Benchmark]
    public int SortObjects()
    {
        return _order.Sort(_rows, _comparison).Length;
    }

    private ObjectComparison CreateComparison()
    {
        var comparison = new ObjectComparison(ObjectCount);
        for (var index = 0; index < ObjectCount; index++)
        {
            comparison.Add(index, SampleObjects.CreateObject(index), _objects.CreateMembers(index));
        }

        return comparison;
    }
}

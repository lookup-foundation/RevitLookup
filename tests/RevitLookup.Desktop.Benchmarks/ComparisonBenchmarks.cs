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
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain  MaxIterationCount=20
// The time of CreateSubset with 300,000 objects differs between 239 and 297 ms from one start to the next
//
// | Method       | ObjectCount | Mean           | Error       | StdDev      | Gen0       | Gen1       | Gen2      | Allocated     |
// |------------- |------------ |---------------:|------------:|------------:|-----------:|-----------:|----------:|--------------:|
// | AddObjects   | 5000        |    35,942.1 us |   226.72 us |   212.08 us |  1142.8571 |   785.7143 |  214.2857 |   53263.52 KB |
// | CreateGroups | 5000        |     2,332.4 us |    23.85 us |    22.31 us |   160.1563 |   128.9063 |  109.3750 |    4849.59 KB |
// | CreateSubset | 5000        |     2,143.7 us |    15.46 us |    12.91 us |   242.1875 |   187.5000 |  132.8125 |    8111.74 KB |
// | SortObjects  | 5000        |       129.2 us |     0.84 us |     0.79 us |     2.1973 |          - |         - |     118.84 KB |
// | AddObjects   | 300000      | 3,482,188.0 us | 8,552.20 us | 7,581.30 us | 52000.0000 | 51000.0000 | 1000.0000 | 2934897.73 KB |
// | CreateGroups | 300000      |   109,165.1 us |   625.31 us |   522.17 us |   200.0000 |   200.0000 |  200.0000 |  200748.16 KB |
// | CreateSubset | 300000      |   292,537.5 us | 4,163.72 us | 3,894.75 us |  1500.0000 |  1000.0000 |         - |  368714.77 KB |
// | SortObjects  | 300000      |    17,785.5 us |    72.96 us |    68.25 us |          - |          - |         - |    7033.02 KB |

/// <summary>
///     Measures the time and the memory of the distributions of the values of a set.
/// </summary>
[InProcess]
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
        return CreateComparison().Members.Sum(member => member.Frequencies.Count);
    }

    /// <summary>
    ///     Creates the columns of the charts and the most frequent values of all members.
    /// </summary>
    /// <returns>The number of the columns and of the values.</returns>
    [Benchmark]
    public int CreateGroups()
    {
        return _comparison.Members.Select(member => new Distribution(member, NumberFormat.AllDigits)).Sum(distribution => distribution.HasRanges ? distribution.GetRanges().Count : distribution.GetFrequentValues(ComparedMemberRow.VisibleValueCount).All.Count);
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

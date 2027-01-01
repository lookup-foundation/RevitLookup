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
using RevitLookup.Contracts.Search;

namespace RevitLookup.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 5.29GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
//
// | Method        | Mean     | Error    | StdDev    | Median   | Gen0      | Gen1     | Gen2     | Allocated |
// |-------------- |---------:|---------:|----------:|---------:|----------:|---------:|---------:|----------:|
// | FindLevel     | 24.43 ms | 0.847 ms |  2.334 ms | 24.22 ms | 1593.7500 | 281.2500 | 156.2500 |  77.83 MB |
// | FindParameter | 25.66 ms | 0.477 ms |  0.908 ms | 25.33 ms | 2312.5000 | 312.5000 | 312.5000 | 112.12 MB |
// | CompareNumber | 52.43 ms | 5.069 ms | 14.215 ms | 48.35 ms | 2785.7143 | 214.2857 | 214.2857 | 135.57 MB |

/// <summary>
///     Measures the search among 300,000 elements without the calls of the Revit API.
/// </summary>
/// <remarks>Each element except a level and a type has a length in feet. The document shows it in millimeters.</remarks>
[InProcess]
[MemoryDiagnoser]
public class FindElementsBenchmarks
{
    private const int ElementCount = 300_000;

    private IServiceScope _connection = null!;
    private ISearch _search = null!;
    private ServiceProvider _services = null!;

    /// <summary>
    ///     Creates the document.
    /// </summary>
    [GlobalSetup]
    public void Create()
    {
        _services = new ServiceCollection().AddSampleRevit(SampleElements.CreateDocument(ElementCount)).AddBackend<SampleDocument>().BuildServiceProvider();
        _connection = _services.CreateScope();
        _search = _connection.ServiceProvider.GetRequiredService<ISearch>();
    }

    /// <summary>
    ///     Releases the document.
    /// </summary>
    [GlobalCleanup]
    public void Release()
    {
        _connection.Dispose();
        _services.Dispose();
    }

    /// <summary>
    ///     Counts the elements with a level.
    /// </summary>
    [Benchmark]
    public Task<int> FindLevel()
    {
        return CountAsync(new FindElementsRequest { Level = "Level 1", Conditions = [], Skip = 0, Take = 0 });
    }

    /// <summary>
    ///     Counts the elements with a parameter.
    /// </summary>
    [Benchmark]
    public Task<int> FindParameter()
    {
        return CountAsync(new FindElementsRequest { Parameter = SampleParameters.LengthName, Conditions = [], Skip = 0, Take = 0 });
    }

    /// <summary>
    ///     Compares the number of a parameter of each element.
    /// </summary>
    [Benchmark]
    public Task<int> CompareNumber()
    {
        return CountAsync(new FindElementsRequest { Conditions = [$"{SampleParameters.LengthName} > 5000"], Skip = 0, Take = 0 });
    }

    private async Task<int> CountAsync(FindElementsRequest request)
    {
        var result = await _search.FindAsync(request, CancellationToken.None);

        return result.TotalCount;
    }
}

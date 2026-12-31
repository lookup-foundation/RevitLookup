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
using LookupEngine;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Decomposition;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Backend.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
//
// | Method    | Mean      | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
// |---------- |----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
// | Decompose | 33.239 us | 0.3147 us | 0.2628 us |  1.00 |    0.01 | 3.2959 | 1.0376 |  168162 B |       1.000 |
// | RunSteps  |  6.663 us | 0.0378 us | 0.0354 us |  0.20 |    0.00 | 0.0076 |      - |     424 B |       0.003 |
// | Read      | 99.071 us | 1.9790 us | 2.1175 us |  2.98 |    0.07 | 8.1787 | 3.5400 |  415181 B |       2.469 |

/// <summary>
///     Measures what the add-in adds to the calls of 200 members of one object.
/// </summary>
[InProcess]
[MemoryDiagnoser]
public class ReadMembersBenchmarks
{
    private readonly object _object = new SampleObject();
    private readonly ServiceProvider _services = new ServiceCollection().AddSampleRevit(new SampleDocument()).AddBackend<SampleDocument>().BuildServiceProvider();
    private IServiceScope _connection = null!;
    private DescriptorMap _descriptors = null!;
    private IInspection _inspection = null!;
    private RevitQueue _queue = null!;
    private ReadMembersRequest _request = null!;

    /// <summary>
    ///     Opens the object.
    /// </summary>
    [GlobalSetup]
    public async Task OpenAsync()
    {
        _connection = _services.CreateScope();
        _descriptors = _services.GetRequiredService<IRevitModel<SampleDocument>>().Descriptors;
        _inspection = _connection.ServiceProvider.GetRequiredService<IInspection>();
        _queue = _services.GetRequiredService<RevitQueue>();
        var description = await _inspection.OpenAsync(new OpenObjectRequest { Path = "Object" }, CancellationToken.None);

        _request = new ReadMembersRequest
        {
            ObjectIds = [description.ObjectId],
            MaxItemCount = 10,
            MaxTextLength = 1000,
            TimeLimitMilliseconds = int.MaxValue
        };
    }

    /// <summary>
    ///     Releases the object.
    /// </summary>
    [GlobalCleanup]
    public void Release()
    {
        _connection.Dispose();
        _services.Dispose();
    }

    /// <summary>
    ///     Reads the members with LookupEngine.
    /// </summary>
    [Benchmark(Baseline = true)]
    public List<DecomposedMember> Decompose()
    {
        return LookupComposer.DecomposeMembers(_object, new DecomposeOptions
        {
            Descriptors = _descriptors,
            EnableExtensions = true,
            EnableRedirection = true,
            MaxItems = 0
        });
    }

    /// <summary>
    ///     Runs a request with one empty step for each member.
    /// </summary>
    [Benchmark]
    public Task<object> RunSteps()
    {
        return _queue.RunAsync(CreateSteps(), CancellationToken.None);
    }

    /// <summary>
    ///     Reads the members with a request of the window and releases their values.
    /// </summary>
    [Benchmark]
    public async Task<ReadMembersResult> Read()
    {
        var result = await _inspection.ReadMembersAsync(_request, CancellationToken.None);
        await _inspection.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = GetObjectIds(result) }, CancellationToken.None);

        return result;
    }

    private IEnumerable<object?> CreateSteps()
    {
        for (var i = 1; i < SampleObjectDescriptor.MemberCount; i++)
        {
            yield return null;
        }

        yield return _object;
    }

    private static List<string> GetObjectIds(ReadMembersResult result)
    {
        var objectIds = new List<string>();

        foreach (var member in result.Objects[0].Members)
        {
            switch (member.Value)
            {
                case ObjectValue value:
                    objectIds.Add(value.ObjectId);
                    break;
                case CollectionValue value:
                    objectIds.Add(value.ObjectId);
                    break;
            }
        }

        return objectIds;
    }
}

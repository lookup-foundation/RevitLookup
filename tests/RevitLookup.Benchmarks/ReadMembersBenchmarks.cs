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

using System.Text.Json;
using BenchmarkDotNet.Attributes;
using LookupEngine;
using LookupEngine.Abstractions;
using LookupEngine.Abstractions.Decomposition;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Backend;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Serialization;
using RevitLookup.Ipc.Connections;
using RevitLookup.Ipc.Pipes;

namespace RevitLookup.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
// Other programs used the processor during the measurement
//
// | Method      | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
// |------------ |-----------:|----------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
// | Decompose   |  26.076 us | 0.1852 us | 0.1642 us |  1.00 |    0.01 |  2.5635 | 0.7324 |  129437 B |       1.000 |
// | RunSteps    |   6.812 us | 0.0228 us | 0.0202 us |  0.26 |    0.00 |  0.0076 |      - |     424 B |       0.003 |
// | Read        | 105.857 us | 1.0621 us | 0.9935 us |  4.06 |    0.04 |  8.6670 | 3.7842 |  436040 B |       3.369 |
// | Serialize   |  68.634 us | 0.7501 us | 0.7017 us |  2.63 |    0.03 |  1.2207 |      - |   62352 B |       0.482 |
// | Deserialize | 209.185 us | 1.1091 us | 0.9832 us |  8.02 |    0.06 |  3.9063 | 0.9766 |  198072 B |       1.530 |
// | Request     | 507.819 us | 5.5391 us | 4.9103 us | 19.48 |    0.22 | 13.6719 | 5.8594 |  707766 B |       5.468 |

/// <summary>
///     Measures what the add-in and the connection add to the calls of 200 members of one object.
/// </summary>
[InProcess]
public class ReadMembersBenchmarks
{
    private readonly object _object = new SampleObject();
    private readonly ServiceProvider _services = new ServiceCollection().AddSampleRevit(new SampleDocument()).AddBackend<SampleDocument>().BuildServiceProvider();
    private AddinClient _client = null!;
    private IServiceScope _connection = null!;
    private DescriptorMap _descriptors = null!;
    private IInspection _inspection = null!;
    private byte[] _json = null!;
    private RevitQueue _queue = null!;
    private ReadMembersRequest _request = null!;
    private ReadMembersResult _result = null!;
    private AddinServer _server = null!;

    /// <summary>
    ///     Opens the object and connects both ends of a named pipe.
    /// </summary>
    [GlobalSetup]
    public async Task OpenAsync()
    {
        _connection = _services.CreateScope();
        _descriptors = _services.GetRequiredService<DescriptorMap>();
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

        _result = await _inspection.ReadMembersAsync(_request, CancellationToken.None);
        _json = JsonSerializer.SerializeToUtf8Bytes(_result, ContractJsonContext.Default.ReadMembersResult);

        var pipeName = PipeServer.CreateName();
        var serverPipe = PipeServer.Create(pipeName);
        var clientPipe = await PipeClient.ConnectAsync(pipeName, TimeSpan.FromSeconds(10), CancellationToken.None);
        await serverPipe.WaitForConnectionAsync();
        _server = AddinServer.Open(serverPipe, new AddinContracts { Session = new SampleSession(), Inspection = _inspection }, NullLogger.Instance);
        _client = AddinClient.Open(clientPipe, NullLogger.Instance);
        await _client.InitializeAsync(CancellationToken.None);
    }

    /// <summary>
    ///     Closes the pipe and releases the object.
    /// </summary>
    [GlobalCleanup]
    public void Release()
    {
        _client.Dispose();
        _server.Dispose();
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
    public Task<ReadMembersResult> Read()
    {
        return ReadAsync(_inspection);
    }

    /// <summary>
    ///     Writes the JSON of the response.
    /// </summary>
    [Benchmark]
    public byte[] Serialize()
    {
        return JsonSerializer.SerializeToUtf8Bytes(_result, ContractJsonContext.Default.ReadMembersResult);
    }

    /// <summary>
    ///     Reads the JSON of the response.
    /// </summary>
    [Benchmark]
    public ReadMembersResult? Deserialize()
    {
        return JsonSerializer.Deserialize(_json, ContractJsonContext.Default.ReadMembersResult);
    }

    /// <summary>
    ///     Reads the members with a request over the pipe and releases their values without one.
    /// </summary>
    [Benchmark]
    public Task<ReadMembersResult> Request()
    {
        return ReadAsync(_client.Inspection);
    }

    private async Task<ReadMembersResult> ReadAsync(IInspection inspection)
    {
        var result = await inspection.ReadMembersAsync(_request, CancellationToken.None);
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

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
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Pipes;
using RevitLookup.Contracts.Serialization;

namespace RevitLookup.Contracts.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//   DefaultJob : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// | Method      | Mean      | Error    | StdDev   | Gen0   | Gen1   | Allocated |
// |------------ |----------:|---------:|---------:|-------:|-------:|----------:|
// | Serialize   |  58.45 us | 0.182 us | 0.152 us | 1.1597 |      - |  58.41 KB |
// | Deserialize | 183.96 us | 0.902 us | 0.844 us | 3.1738 | 0.7324 | 167.49 KB |
// | Request     | 315.68 us | 1.674 us | 1.566 us | 1.9531 |      - | 174.08 KB |

/// <summary>
///     Measures the response with the values of 200 members of one object.
/// </summary>
[MemoryDiagnoser]
public class ReadMembersBenchmarks
{
    private const int MemberCount = 200;

    private readonly ReadMembersRequest _request = new() { ObjectIds = ["o:41"], MaxItemCount = 10, MaxTextLength = 1000, TimeLimitMilliseconds = 100 };
    private readonly ReadMembersResult _result = CreateResult();
    private readonly byte[] _json = JsonSerializer.SerializeToUtf8Bytes(CreateResult(), ContractJsonContext.Default.ReadMembersResult);

    private AddinClient _client = null!;
    private AddinServer _server = null!;

    /// <summary>
    ///     Connects both ends over a named pipe.
    /// </summary>
    [GlobalSetup]
    public async Task ConnectAsync()
    {
        var pipeName = $"RevitLookup.Benchmarks.{Guid.NewGuid():N}";
        var serverPipe = PipeServer.Create(pipeName);
        var clientPipe = await PipeClient.ConnectAsync(pipeName, TimeSpan.FromSeconds(10), CancellationToken.None);
        await serverPipe.WaitForConnectionAsync();

        var addin = new FakeAddin(_result);
        _server = AddinServer.Open(serverPipe, new AddinContracts { Session = addin, Inspection = addin }, NullLogger.Instance);
        _client = AddinClient.Open(clientPipe, NullLogger.Instance);
        await _client.InitializeAsync(CancellationToken.None);
    }

    /// <summary>
    ///     Closes the connection.
    /// </summary>
    [GlobalCleanup]
    public void Disconnect()
    {
        _client.Dispose();
        _server.Dispose();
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
    ///     Sends the request and receives the response over the pipe.
    /// </summary>
    [Benchmark]
    public Task<ReadMembersResult> Request()
    {
        return _client.Inspection.ReadMembersAsync(_request, CancellationToken.None);
    }

    private static ReadMembersResult CreateResult()
    {
        var members = Enumerable.Range(0, MemberCount).Select(index => new InspectedMember
        {
            Kind = MemberKind.Property,
            Name = $"Member{index}",
            DeclaringType = "Autodesk.Revit.DB.Wall",
            ReturnType = "Autodesk.Revit.DB.WallType",
            CanWrite = false,
            State = MemberState.Evaluated,
            Value = CreateValue(index),
            ComputationMilliseconds = 0.021,
            AllocatedBytes = 312
        });

        return new ReadMembersResult { Objects = [new InspectedMembers { ObjectId = "o:41", Members = members.ToArray() }] };
    }

    private static InspectedValue CreateValue(int index)
    {
        return (index % 5) switch
        {
            0 => new ObjectValue { ObjectId = $"o:{index}", Text = "Interior - Partition, ID6515" },
            1 => new TextValue { Text = "Gypsum Wall Board" },
            2 => new BooleanValue { Value = true, Text = "true" },
            3 => new NumberValue { Value = 0.4101049869, Text = "0.4101049869" },
            _ => new CollectionValue { ObjectId = $"o:{index}", ItemCount = 35, FirstItems = ["850211", "850212", "850213"], Text = "35 items" }
        };
    }
}

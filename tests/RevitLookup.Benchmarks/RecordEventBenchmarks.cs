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

using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend;
using RevitLookup.Backend.Events;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Events;

namespace RevitLookup.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
//
// | Method | CallDepth | Mean      | Error     | StdDev    | Gen0   | Gen1   | Allocated |
// |------- |---------- |----------:|----------:|----------:|-------:|-------:|----------:|
// | Record | 20        |  6.070 us | 0.0294 us | 0.0261 us | 0.2670 |      - |  13.14 KB |
// | Record | 60        | 10.945 us | 0.1795 us | 0.1591 us | 0.5035 | 0.0153 |  25.21 KB |
// | Record | 120       | 17.669 us | 0.0808 us | 0.0756 us | 0.8545 | 0.0305 |  43.32 KB |

/// <summary>
///     Measures the time that the handler of an event takes on the Revit thread.
/// </summary>
/// <remarks>The handler stores the arguments and searches the whole call stack, because the stack contains no method of an add-in.</remarks>
[InProcess]
[MemoryDiagnoser]
public class RecordEventBenchmarks
{
    private readonly SampleEventSender _sender = new();
    private int _callCount;
    private IServiceScope _connection = null!;
    private ServiceProvider _services = null!;

    /// <summary>
    ///     Gets or sets the number of the methods between Revit and the handler.
    /// </summary>
    [Params(20, 60, 120)]
    public int CallDepth { get; set; }

    /// <summary>
    ///     Starts the recording. The client releases the arguments of each event.
    /// </summary>
    [GlobalSetup]
    public async Task SubscribeAsync()
    {
        _services = new ServiceCollection()
            .AddSampleRevit(new SampleDocument())
            .AddSingleton<IRevitEventSenders>(_sender)
            .AddSingleton<IEventCallerFinder>(new AddinCallerFinder(typeof(RecordedEvent).Assembly))
            .AddBackend<SampleDocument>()
            .BuildServiceProvider();

        _connection = _services.CreateScope();
        var registry = _connection.ServiceProvider.GetRequiredService<ObjectRegistry<SampleDocument>>();
        var events = _connection.ServiceProvider.GetRequiredService<IEvents>();
        events.Raised += (_, recordedEvent) => registry.Release([recordedEvent.ObjectId]);
        var result = await events.GetNamesAsync(CancellationToken.None);
        await events.SubscribeAsync(new SubscribeRequest { Names = result.Names }, CancellationToken.None);
    }

    /// <summary>
    ///     Ends the recording.
    /// </summary>
    [GlobalCleanup]
    public void Unsubscribe()
    {
        _connection.Dispose();
        _services.Dispose();
    }

    /// <summary>
    ///     Raises one event.
    /// </summary>
    /// <returns>The number of the calls.</returns>
    [Benchmark]
    public int Record()
    {
        Call(CallDepth);

        return _callCount;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Call(int depth)
    {
        if (depth == 0)
        {
            _sender.Raise();
        }
        else
        {
            Call(depth - 1);
        }

        // The compiler can't replace the call with a jump
        _callCount++;
    }
}

/// <summary>
///     Represents an object with one event.
/// </summary>
internal sealed class SampleEventSender : IRevitEventSenders
{
    /// <summary>
    ///     An event that <see cref="Raise" /> raises.
    /// </summary>
    public event EventHandler<EventArgs>? Raised;

    /// <inheritdoc />
    public event EventHandler? Changed
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public IReadOnlyList<RevitEvent> Events { get; } = [..RevitEvent.GetEvents(typeof(SampleEventSender))];

    /// <inheritdoc />
    public IReadOnlyList<object> Current => [this];

    /// <summary>
    ///     Raises the event.
    /// </summary>
    public void Raise()
    {
        Raised?.Invoke(this, EventArgs.Empty);
    }
}

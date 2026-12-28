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
using RevitLookup.Contracts.Events;
using RevitLookup.Events;
using RevitLookup.Inspection.Objects;
using RevitLookup.Threading;

namespace RevitLookup.Benchmarks;

/// <summary>
///     Measures the time that the handler of an event takes on the Revit thread.
/// </summary>
/// <remarks>The handler stores the arguments and searches the whole call stack, because the stack contains no method of an add-in.</remarks>
[InProcess]
[MemoryDiagnoser]
public class RecordEventBenchmarks
{
    private readonly RevitQueue _queue = new(new ImmediateRevitThread(), TimeProvider.System);
    private readonly SampleEventSender _sender = new();
    private int _callCount;
    private RevitEvents<SampleDocument> _events = null!;
    private OpenObjects<SampleDocument> _objects = null!;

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
        _objects = new OpenObjects<SampleDocument>(_queue, new SampleModel(new SampleDocument()));
        _events = new RevitEvents<SampleDocument>(_objects, _sender, new AddinCallFinder(typeof(RecordedEvent).Assembly), TimeProvider.System);
        _events.Raised += (_, recordedEvent) => _objects.Registry.Release([recordedEvent.ObjectId]);
        var result = await _events.GetNamesAsync(CancellationToken.None);
        await _events.SubscribeAsync(new SubscribeRequest { Names = result.Names }, CancellationToken.None);
    }

    /// <summary>
    ///     Ends the recording.
    /// </summary>
    [GlobalCleanup]
    public void Unsubscribe()
    {
        _events.Dispose();
        _objects.Dispose();
        _queue.Dispose();
    }

    /// <summary>
    ///     Raises one event.
    /// </summary>
    [Benchmark]
    public void Record()
    {
        Call(CallDepth);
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
    public IReadOnlyList<Type> Types { get; } = [typeof(SampleEventSender)];

    /// <inheritdoc />
    public IReadOnlyList<object> Current => [this];

    /// <summary>
    ///     Raises the event.
    /// </summary>
    public void Raise()
    {
        Raised?.Invoke(this, new EventArgs());
    }
}

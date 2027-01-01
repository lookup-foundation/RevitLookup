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

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Cli.Tests.Inspection;

/// <summary>
///     Records the names of the requests before the emulated Revit receives them.
/// </summary>
[SuppressMessage("ReSharper", "ClassCanBeSealed.Global", Justification = "DispatchProxy creates a class derived from this one.")]
internal class RecordedInspection : DispatchProxy
{
    private IInspection _inspection = null!;
    private ConcurrentQueue<string> _requests = null!;

    /// <summary>
    ///     Creates the implementation that records its requests.
    /// </summary>
    /// <param name="inspection">The implementation that returns the results.</param>
    /// <param name="requests">The queue that receives the names of the methods.</param>
    /// <returns>The recorded implementation.</returns>
    public static IInspection Create(IInspection inspection, ConcurrentQueue<string> requests)
    {
        var proxy = Create(typeof(IInspection), typeof(RecordedInspection));
        var recordedInspection = (RecordedInspection)proxy;
        recordedInspection._inspection = inspection;
        recordedInspection._requests = requests;

        return (IInspection)proxy;
    }

    /// <inheritdoc />
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        _requests.Enqueue(targetMethod!.Name);

        return targetMethod.Invoke(_inspection, BindingFlags.DoNotWrapExceptions, binder: null, args, culture: null);
    }
}

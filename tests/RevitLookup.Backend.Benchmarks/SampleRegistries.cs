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

using System.Collections;
using RevitLookup.Backend.Inspection.EntryPoints;

namespace RevitLookup.Backend.Benchmarks;

/// <summary>
///     Represents a Revit without registered objects.
/// </summary>
internal sealed class SampleRegistries : IRevitRegistries
{
    /// <inheritdoc />
    public object Revit { get; } = new SampleObject();

    /// <inheritdoc />
    public object Application { get; } = new SampleObject();

    /// <inheritdoc />
    public object UIApplication { get; } = new SampleObject();

    /// <inheritdoc />
    public object UIControlledApplication { get; } = new SampleObject();

    /// <inheritdoc />
    public object Ribbon { get; } = Array.Empty<object>();

    /// <inheritdoc />
    public IEnumerable Commands { get; } = Array.Empty<object>();

    /// <inheritdoc />
    public object PerformanceAdviser { get; } = new SampleObject();

    /// <inheritdoc />
    public IEnumerable Rules { get; } = Array.Empty<object>();

    /// <inheritdoc />
    public IEnumerable Updaters { get; } = Array.Empty<object>();

    /// <inheritdoc />
    public IEnumerable Schemas { get; } = Array.Empty<object>();

    /// <inheritdoc />
    public IEnumerable ExternalServices { get; } = Array.Empty<object>();

    /// <inheritdoc />
    public string? GetName(object registeredObject)
    {
        return null;
    }

    /// <inheritdoc />
    public string GetKey(object registeredObject)
    {
        throw new NotSupportedException();
    }

    /// <inheritdoc />
    public bool IsApplicationObject(object value)
    {
        return false;
    }
}

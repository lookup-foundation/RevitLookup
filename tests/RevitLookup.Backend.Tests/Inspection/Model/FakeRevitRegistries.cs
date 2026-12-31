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
using RevitLookup.Backend.Tests.Events;

namespace RevitLookup.Backend.Tests.Inspection.Model;

/// <summary>
///     Represents the objects of a fake Revit that belong to no document.
/// </summary>
internal sealed class FakeRevitRegistries : IRevitRegistries
{
    /// <inheritdoc />
    public object Revit => this;

    /// <inheritdoc />
    public object Application { get; } = new SampleApplication();

    /// <inheritdoc />
    public object UIApplication { get; } = new SampleColor();

    /// <inheritdoc />
    public object UIControlledApplication { get; } = new SampleColor();

    /// <inheritdoc />
    public object Ribbon { get; } = new SampleRibbon();

    /// <inheritdoc />
    public IEnumerable Commands { get; } = new[] { new SampleCommand("Door"), new SampleCommand("ArchitecturalWall") };

    /// <inheritdoc />
    public object PerformanceAdviser { get; } = new SampleColor();

    /// <inheritdoc />
    public IEnumerable Rules { get; } = new[] { new SampleRule(isEnabled: true, name: "Views with shadows"), new SampleRule(isEnabled: false, name: "Unused materials") };

    /// <inheritdoc />
    public IEnumerable Updaters { get; } = Array.Empty<object>();

    /// <inheritdoc />
    public IEnumerable Schemas { get; } = new[] { new SampleSchema("Panel", new Guid("0f8c1f6e-7a55-4c39-9a4e-0d2d1f1f7b10")), new SampleSchema("door", new Guid("7b1d9d3c-52a4-4c63-8a0e-5f7f1c9f3a21")) };

    /// <inheritdoc />
    public IEnumerable ExternalServices { get; } = new[] { new SampleService("Export"), new SampleService("Export"), new SampleService("Preview\r\nof a wall") };

    /// <inheritdoc />
    public string? GetName(object registeredObject)
    {
        return registeredObject switch
        {
            SampleRibbonPart part => part.Name,
            SampleRule rule => rule.Name,
            SampleSchema schema => schema.Name,
            SampleService service => service.Name,
            _ => null
        };
    }

    /// <inheritdoc />
    public string GetKey(object registeredObject)
    {
        return registeredObject is SampleSchema schema ? schema.Guid.ToString() : ((SampleCommand)registeredObject).Name;
    }

    /// <inheritdoc />
    public bool IsApplicationObject(object value)
    {
        return value is SampleRibbon;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return "Autodesk Revit 2027";
    }
}

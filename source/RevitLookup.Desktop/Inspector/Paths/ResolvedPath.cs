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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects;

namespace RevitLookup.Desktop.Inspector.Paths;

/// <summary>
///     Represents the objects on a path that Revit returned.
/// </summary>
/// <param name="start">The first object of the path.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <remarks>The disposal releases the objects. The steps of the breadcrumbs retain them before it.</remarks>
internal sealed class ResolvedPath(InspectedObject start, OpenObjects openObjects) : IDisposable
{
    private readonly List<string> _objectIds = [start.ObjectId];
    private readonly List<InspectorTarget> _targets = [];

    /// <summary>
    ///     Gets the first object of the path.
    /// </summary>
    public InspectedObject Start => start;

    /// <summary>
    ///     Gets the contents of the breadcrumbs from the start of the path to the last object.
    /// </summary>
    public IReadOnlyList<InspectorTarget> Targets => _targets;

    /// <summary>
    ///     Gets the last member of the path if its value doesn't open, or <see langword="null" />.
    /// </summary>
    public InspectedMember? Member { get; set; }

    /// <summary>
    ///     Gets the variant at the end of the path if it has an exception; otherwise, <see langword="null" />.
    /// </summary>
    public InspectedObject? FailedVariant { get; set; }

    /// <summary>
    ///     Adds an object to the breadcrumbs.
    /// </summary>
    /// <param name="target">The object.</param>
    public void Add(InspectorTarget target)
    {
        _targets.Add(target);
    }

    /// <summary>
    ///     Adds an object that the disposal releases.
    /// </summary>
    /// <param name="objectId">The identifier that Revit returned.</param>
    public void RegisterForDispose(string objectId)
    {
        _objectIds.Add(objectId);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        openObjects.Release(_objectIds);
    }
}

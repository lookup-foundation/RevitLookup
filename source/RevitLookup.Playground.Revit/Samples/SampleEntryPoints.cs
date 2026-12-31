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

using Autodesk.RevitSamples;
using Bogus;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Inspection.EntryPoints;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Session;

namespace RevitLookup.Playground.Revit.Samples;

/// <summary>
///     Represents the entry points of the emulated Revit: the objects of the API and the samples with each kind of value.
/// </summary>
/// <param name="revitEntryPoints">The objects of the API.</param>
/// <param name="session">The session that delays a slow method.</param>
internal sealed class SampleEntryPoints(RevitEntryPoints revitEntryPoints, SampleSession session) : IRevitEntryPoints
{
    private const string SamplesStart = "Samples";
    private static readonly int[] ItemCounts = [10, 1_000, 10_000];

    /// <inheritdoc />
    public EntryPoint Root
    {
        get
        {
            var root = revitEntryPoints.Root;

            return root with { GetChildren = () => [..root.GetChildren!.Invoke(), new EntryPoint("Samples", SamplesStart) { GetChildren = GetSamples }] };
        }
    }

    /// <summary>
    ///     Gets the samples. Their classes are the same, and their values and the numbers of their items differ.
    /// </summary>
    private IReadOnlyList<EnumerableSample> Samples => field ??= [..ItemCounts.Select(CreateSample)];

    /// <inheritdoc />
    public object? Find(string pathStart)
    {
        return pathStart == SamplesStart ? Samples : revitEntryPoints.Find(pathStart);
    }

    /// <inheritdoc />
    public bool IsApplicationObject(object value)
    {
        return value is EnumerableSample or IEnumerable<EnumerableSample> || revitEntryPoints.IsApplicationObject(value);
    }

    /// <summary>
    ///     Returns the first sample.
    /// </summary>
    /// <returns>The sample with the path that opens it.</returns>
    public InspectedSource<Document> GetFirstSample()
    {
        var entryPoint = GetSamples()[0];

        return new InspectedSource<Document>(entryPoint.Value!, Document: null, entryPoint.Path);
    }

    private IReadOnlyList<EntryPoint> GetSamples()
    {
        return [..Samples.Select(static sample => new EntryPoint(sample.Name, SamplesStart + ItemStep.FormatKey(sample.Name)) { Value = sample })];
    }

    private EnumerableSample CreateSample(int itemCount, int index)
    {
        var name = $"Sample {index + 1}";

        return new EnumerableSample(name, itemCount, new Faker { Random = SampleRandom.Create(name) }, session);
    }
}

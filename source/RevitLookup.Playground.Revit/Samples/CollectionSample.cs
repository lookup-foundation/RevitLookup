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

using Autodesk.Revit.DB;
using Bogus;

namespace Autodesk.RevitSamples;

/// <summary>The collections with different sizes and items.</summary>
public class CollectionSample : ObjectSample
{
    private const int LargeCollectionSize = 100_000;

    internal CollectionSample(string name, Faker faker) : base(name, faker)
    {
        ShortCollection = faker.Lorem.Sentences(3).Split('\n');
        MixedCollection = [name, faker.Random.Int(), null, "", Opaque, Vector, ElementId.InvalidElementId, NestedObject];
        Dictionary = Enumerable.Range(1, 12).ToDictionary(static number => $"Room {number:000}", _ => Math.Round(faker.Random.Double(4, 60), 2));
        NestedCollections = [[], [..faker.Random.Digits(3)], [..faker.Random.Digits(40)]];
    }

    public IReadOnlyList<string>? MissingCollection => null;
    public IReadOnlyList<string> EmptyCollection => [];
    public IReadOnlyList<string> ShortCollection { get; }
    public IReadOnlyList<object?> MixedCollection { get; }
    public IReadOnlyList<int> LargeCollection { get; } = [..Enumerable.Range(1, LargeCollectionSize)];
    public IReadOnlyDictionary<string, double> Dictionary { get; }
    public IReadOnlyList<IReadOnlyList<int>> NestedCollections { get; }
}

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
using Autodesk.Revit.DB;
using Bogus;
using RevitLookup.Playground.Revit.Model.Session;

namespace Autodesk.RevitSamples;

/// <summary>The object that is a collection with different items.</summary>
public class EnumerableSample : EventSample, IEnumerable<object?>
{
    private readonly int _itemCount;

    internal EnumerableSample(string name, int itemCount, Faker faker, SampleSession session) : base(name, faker, session)
    {
        _itemCount = itemCount;
    }

    public IEnumerator<object?> GetEnumerator()
    {
        return Enumerable.Range(1, _itemCount).Select(CreateItem).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private object? CreateItem(int number)
    {
        return (number % 8) switch
        {
            1 => number * Fraction,
            2 => Palette[number / 8 % Palette.Count],
            3 => null,
            4 => new XYZ(number, 0, 0),
            5 => MultilineText,
            6 => NestedObject,
            7 => Date.AddDays(number),
            _ => $"Item {number}"
        };
    }
}

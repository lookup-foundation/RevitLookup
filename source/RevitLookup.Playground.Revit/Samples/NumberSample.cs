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
using RevitLookup.Playground.Revit.Model.Geometry;

namespace Autodesk.RevitSamples;

/// <summary>The numbers with special values, and an object with a quantity.</summary>
public class NumberSample : TextSample
{
    internal NumberSample(string name, Faker faker) : base(name, faker)
    {
        var length = faker.Random.Int(1_000, 12_000) / 1_000d;

        Integer = faker.Random.Int(1, 10_000);
        Fraction = faker.Random.Double() * 100;
        NegativeNumber = -faker.Random.Decimal(1, 1_000);
        Length = Curve.Create(SpaceCurve.CreateLine(new SpacePoint(0, 0, 0), new SpacePoint(length, 0, 0), length), element: null);
    }

    public int Integer { get; }
    public double Fraction { get; }
    public decimal NegativeNumber { get; }
    public double LargestNumber => double.MaxValue;
    public double SmallestNumber => double.Epsilon;
    public double NotANumber => double.NaN;
    public double Infinity => double.PositiveInfinity;
    public int? MissingNumber => null;
    public bool TrueValue => true;
    public bool FalseValue => false;
    public Curve Length { get; }
}

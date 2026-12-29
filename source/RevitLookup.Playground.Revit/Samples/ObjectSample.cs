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

using System.Windows.Media.Imaging;
using Autodesk.Revit.DB;
using Bogus;
using RevitLookup.Playground.Revit.Model;

namespace Autodesk.RevitSamples;

/// <summary>The objects, the identifiers, and the structures of .NET and Revit.</summary>
public class ObjectSample : ColorSample
{
    private static readonly DateTime FirstDate = new(2027, 1, 1, 8, 30, 0);

    internal ObjectSample(string name, Faker faker) : base(name, faker)
    {
        var random = faker.Random;

        NestedObject = new TextSample($"{name}, nested object", faker);
        Date = FirstDate.AddMinutes(random.Int(0, 500_000));
        Duration = TimeSpan.FromSeconds(random.Int(1, 500_000));
        Identifier = random.Guid();
        Day = random.Enum<DayOfWeek>();
        Vector = new XYZ(random.Double(-1), random.Double(-1), random.Double(-1)).Normalize();
        Point = new XYZ(random.Double(-100, 100), random.Double(-100, 100), 0);
        SurfacePoint = new UV(random.Double(), random.Double());
    }

    public TextSample NestedObject { get; }
    public TextSample? MissingObject => null;
    public ElementId ValidId => new(BuiltInCategory.OST_Walls);
    public ElementId InvalidId => ElementId.InvalidElementId;
    public ForgeTypeId DataType => SpecTypeId.Length;
    public Type ClassType => typeof(EnumerableSample);
    public DayOfWeek Day { get; }
    public FileAttributes Flags => FileAttributes.ReadOnly | FileAttributes.Hidden;
    public DateTime Date { get; }
    public TimeSpan Duration { get; }
    public Guid Identifier { get; }
    public XYZ Vector { get; }
    public XYZ Point { get; }
    public UV SurfacePoint { get; }
    public BitmapSource Image { get; } = new BitmapImage(new SampleImage(64, 32));
}

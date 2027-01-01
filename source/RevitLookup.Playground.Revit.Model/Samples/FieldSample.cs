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

using Bogus;

namespace Autodesk.Revit.Samples;

/// <summary>The fields and the properties with each access modifier.</summary>
public class FieldSample : CollectionSample
{
    public const double Constant = Math.PI;
    public static readonly string StaticField = "The value of a static field";

    public readonly string PublicField;
    protected readonly int ProtectedField;
    private readonly string _privateField;
    private string? _emptyField;

    internal FieldSample(string name, Faker faker) : base(name, faker)
    {
        PublicField = faker.Lorem.Sentence();
        ProtectedField = faker.Random.Int(1, 100);
        _privateField = faker.Lorem.Sentence();
    }

    public static string StaticProperty => "The value of a static property";
    public string PublicProperty => PublicField;
    public string? ChangedProperty { get => _emptyField; set => _emptyField = value; }
    protected int ProtectedProperty => ProtectedField;
    private string PrivateProperty => _privateField;
}

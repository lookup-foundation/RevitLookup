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
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison;

/// <summary>
///     Creates the responses of Revit for the objects of a set.
/// </summary>
internal static class SampleSet
{
    /// <summary>
    ///     Creates the description of an object.
    /// </summary>
    /// <param name="index">The index of the object in the set.</param>
    /// <param name="type">The full name of its class.</param>
    /// <returns>The object.</returns>
    public static InspectedObject CreateObject(int index, string type = "Autodesk.Revit.DB.Wall")
    {
        return new InspectedObject { ObjectId = $"o:{index}", Path = string.Empty, Name = $"Wall {index}", Type = type, BaseTypes = [], Actions = [] };
    }

    /// <summary>
    ///     Creates a property with a value.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="value">The value.</param>
    /// <returns>The member.</returns>
    public static InspectedMember CreateMember(string name, InspectedValue value)
    {
        return new InspectedMember { Kind = MemberKind.Property, Name = name, DeclaringType = "Autodesk.Revit.DB.Wall", ReturnType = "Double", CanWrite = false, State = MemberState.Evaluated, Value = value };
    }

    /// <summary>
    ///     Creates a number.
    /// </summary>
    /// <param name="number">The number.</param>
    /// <returns>The value.</returns>
    public static NumberValue CreateNumber(double number)
    {
        return new NumberValue { Text = $"{number}", Value = number };
    }

    /// <summary>
    ///     Creates a length.
    /// </summary>
    /// <param name="millimeters">The number of millimeters.</param>
    /// <returns>The value with the text of Revit.</returns>
    public static QuantityValue CreateLength(double millimeters)
    {
        return new QuantityValue { Text = $"{millimeters} mm", Value = millimeters, Unit = "mm", InternalValue = millimeters / 304.8 };
    }

    /// <summary>
    ///     Creates the comparison of objects that have one member.
    /// </summary>
    /// <param name="values">The value of each object.</param>
    /// <returns>The comparison.</returns>
    public static ObjectComparison Create(params IReadOnlyList<InspectedValue> values)
    {
        var comparison = new ObjectComparison(values.Count);
        foreach (var (index, value) in values.Index())
        {
            comparison.Add(index, CreateObject(index), [CreateMember("Width", value)]);
        }

        return comparison;
    }

    /// <summary>
    ///     Creates the values of one member.
    /// </summary>
    /// <param name="values">The value of each object.</param>
    /// <returns>The member.</returns>
    public static ComparedMember CreateValues(params IReadOnlyList<InspectedValue> values)
    {
        return Create(values).Members[0];
    }
}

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
using RevitLookup.Playground.Revit.Model.Geometry;
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the members of a duct.
/// </summary>
internal static class DuctValues
{
    private static readonly string[] Systems = ["Supply Air", "Return Air", "Exhaust Air"];

    /// <summary>
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="duct">The duct.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleDuct duct, string memberName)
    {
        return memberName switch
        {
            "MEPSystem" => Object(FindSystem(duct)),
            "ConnectorManager" => new SampleObject("Autodesk.Revit.DB.ConnectorManager", "ConnectorManager") { Description = "2 connectors" },
            "LevelOffset" => SampleGeometry.ToFeet(duct.Geometry!.Axis!.Start.Z - duct.Level!.ElevationMeters),
            // A placeholder is a line, and each duct of the model has a solid
            "IsPlaceholder" => false,
            _ => default(SampleValue?)
        };
    }

    /// <summary>
    ///     Selects the system of a duct. A duct without a connection has none.
    /// </summary>
    private static SampleObject? FindSystem(SampleDuct duct)
    {
        var random = duct.CreateRandom("MEPSystem");

        return new SampleObject("Autodesk.Revit.DB.Mechanical.MechanicalSystem", $"{random.ArrayElement(Systems)} {random.Int(1, 6)}").OrNull(random.Faker, 0.12f);
    }
}

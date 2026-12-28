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

using System.Globalization;
using RevitLookup.Playground.Model.Geometry;
using static RevitLookup.Playground.Model.SampleValues;

namespace RevitLookup.Playground.Model.Elements.Members;

/// <summary>
///     Creates the values of the members of a level and a grid line.
/// </summary>
internal static class DatumValues
{
    /// <summary>
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="datum">The level or the grid line.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleElement datum, string memberName)
    {
        return memberName switch
        {
            "FindAssociatedPlanViewId" => ElementId(datum.Document.GetElements("Views").FirstOrDefault(view => view.Name == datum.Name)),
            "GetPlaneReference" => SampleGeometry.CreateReference(datum, "REFERENCE_TYPE_SURFACE"),
            "GetExtents" => datum.Geometry is { Box: var box }
                ? new SampleObject("Autodesk.Revit.DB.Outline", "Outline") { Description = string.Create(CultureInfo.InvariantCulture, $"{box.Size.X * 1000:0} x {box.Size.Y * 1000:0} mm") }
                : NullObject,
            _ => default(SampleValue?)
        };
    }
}

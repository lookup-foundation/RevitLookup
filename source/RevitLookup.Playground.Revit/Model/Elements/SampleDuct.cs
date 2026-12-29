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

using Autodesk.Revit.DB.Mechanical;
using Bogus;
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents a duct.
/// </summary>
/// <param name="document">The document that contains the duct.</param>
/// <param name="category">The category of the ducts.</param>
/// <param name="index">The index of the duct.</param>
/// <param name="id">The ID of the duct.</param>
internal sealed class SampleDuct(SampleDocument document, SampleCategory category, int index, long id) : SampleElement(document, category, index, id)
{
    /// <summary>
    ///     Gets a value indicating whether the section of the duct is a circle.
    /// </summary>
    public bool IsRound => Name == DuctLayout.RoundType;

    /// <summary>
    ///     Gets the solid of the duct.
    /// </summary>
    public SampleSolid Solid => Geometry!.Solid!;

    /// <summary>
    ///     Gets the width of the section, or the diameter of a circle, in meters.
    /// </summary>
    public double Width => Solid.Section.Outline.Max(static curve => curve.Start.X) * 2;

    /// <summary>
    ///     Gets the height of the section in meters.
    /// </summary>
    public double Height => Geometry!.Box.Size.Z;

    /// <summary>
    ///     Finds the system of the duct.
    /// </summary>
    /// <returns>The system, or <see langword="null" /> if the duct has no connection.</returns>
    public ProjectElement? FindSystem()
    {
        var random = CreateRandom("MEPSystem");

        return ProjectElement.GetSystem(Document, random.Int(0, ProjectElement.SystemCount - 1)).OrNull(random.Faker, 0.12f);
    }

    /// <inheritdoc />
    protected override Element CreateObject()
    {
        return new Duct(this);
    }
}

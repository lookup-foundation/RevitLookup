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

namespace RevitLookup.Playground.Revit.Descriptors;

/// <summary>
///     Describes the geometry of the elements.
/// </summary>
internal static class GeometryDescriptors
{
    /// <summary>
    ///     Gets the map of the classes.
    /// </summary>
    public static DescriptorMap Default { get; } = new DescriptorMapBuilder()
        .Add<XYZ>(static point => new SampleDescriptor(point.ToString()) { FindPreview = () => point.IsUnitLength() ? null : point })
        .Add<BoundingBoxXYZ>(static box => new SampleDescriptor { FindPreview = () => box })
        .Add<Reference>(static reference => new SampleDescriptor($"{reference.ElementReferenceType}"))
        .Add<Curve>(static curve => new SampleDescriptor
        {
            Quantity = curve.IsBound || curve.IsCyclic ? (curve.Length, SpecTypeId.Length) : null,
            FindPreview = () => curve.IsBound || curve.IsCyclic ? curve : null,
            ConfigureMembers = members => members.Member(nameof(Curve.GetEndPoint)).Resolve(() => SampleVariants.CreateForEnds(curve.GetEndPoint))
        })
        .Add<CurveLoop>(static curveLoop => new SampleCollectionDescriptor(curveLoop) { Quantity = (curveLoop.GetExactLength(), SpecTypeId.Length), FindPreview = () => curveLoop })
        .Add<Solid>(static solid => new SampleDescriptor { Quantity = (solid.Volume, SpecTypeId.Volume), FindPreview = () => solid })
        .Add<Face>(static face => new SampleDescriptor { Quantity = (face.Area, SpecTypeId.Area), FindPreview = () => face })
        .Add<Edge>(static edge => new SampleDescriptor { Quantity = (edge.ApproximateLength, SpecTypeId.Length), FindPreview = () => edge })
        .Add<Mesh>(static mesh => new SampleDescriptor { FindPreview = () => mesh })
        .Build();
}

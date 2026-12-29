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

namespace RevitLookup.Descriptors.Spaces;

internal sealed class BoundarySegmentDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorMeasurer
{
    public BoundarySegmentDescriptor(BoundarySegment boundarySegment)
    {
        Name = $"ID{boundarySegment.ElementId}";
        Quantity = boundarySegment.GetCurve() is { } curve ? (curve.Length, SpecTypeId.Length) : null;
    }

    /// <inheritdoc />
    public (double InternalValue, ForgeTypeId SpecTypeId)? Quantity { get; }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(BoundarySegment.Dispose)).Disable();
    }
}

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

using RevitLookup.Descriptors.Previews;

namespace RevitLookup.Descriptors.Geometry.Solids;

internal sealed class EdgeDescriptor : Descriptor, IDescriptorConfigurator, IDescriptorMeasurer, IDescriptorPreviewer
{
    private readonly Edge _edge;

    public EdgeDescriptor(Edge edge)
    {
        _edge = edge;
        Quantity = (edge.ApproximateLength, SpecTypeId.Length);
    }

    /// <inheritdoc />
    public (double InternalValue, ForgeTypeId SpecTypeId)? Quantity { get; }

    /// <inheritdoc />
    public PreviewSource? GetPreviewSource()
    {
        return _edge.ApproximateLength > ShapeSource.MinimumSize ? new ShapeSource(_edge) : null;
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Edge.Dispose)).Disable();
    }
}

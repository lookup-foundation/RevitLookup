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

using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;

namespace RevitLookup.Decomposition.Descriptors;

/// <summary>
///     Represents the <see cref="Autodesk.Revit.DB.SpatialElement" /> exposed to LookupEngine.
/// </summary>
/// <param name="spatialElement">The spatial element to expose.</param>
public sealed class SpatialElementDescriptor(SpatialElement spatialElement) : ElementDescriptor(spatialElement)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(SpatialElement.Dispose)).Disable();
        configuration.Member(nameof(SpatialElement.GetBoundarySegments)).Resolve(ResolveGetBoundarySegments);
        return;

        IVariant ResolveGetBoundarySegments()
        {
            return Variants.Values<IList<IList<BoundarySegment>>>(8)
                .Add(spatialElement.GetBoundarySegments(new SpatialElementBoundaryOptions
                {
                    SpatialElementBoundaryLocation = SpatialElementBoundaryLocation.Center,
                    StoreFreeBoundaryFaces = true
                }), "Center, store free boundary faces")
                .Add(spatialElement.GetBoundarySegments(new SpatialElementBoundaryOptions
                {
                    SpatialElementBoundaryLocation = SpatialElementBoundaryLocation.CoreBoundary,
                    StoreFreeBoundaryFaces = true
                }), "Core boundary, store free boundary faces")
                .Add(spatialElement.GetBoundarySegments(new SpatialElementBoundaryOptions
                {
                    SpatialElementBoundaryLocation = SpatialElementBoundaryLocation.Finish,
                    StoreFreeBoundaryFaces = true
                }), "Finish, store free boundary faces")
                .Add(spatialElement.GetBoundarySegments(new SpatialElementBoundaryOptions
                {
                    SpatialElementBoundaryLocation = SpatialElementBoundaryLocation.CoreCenter,
                    StoreFreeBoundaryFaces = true
                }), "Core center, store free boundary faces")
                .Add(spatialElement.GetBoundarySegments(new SpatialElementBoundaryOptions
                {
                    SpatialElementBoundaryLocation = SpatialElementBoundaryLocation.Center,
                    StoreFreeBoundaryFaces = false
                }), "Center")
                .Add(spatialElement.GetBoundarySegments(new SpatialElementBoundaryOptions
                {
                    SpatialElementBoundaryLocation = SpatialElementBoundaryLocation.CoreBoundary,
                    StoreFreeBoundaryFaces = false
                }), "Core boundary")
                .Add(spatialElement.GetBoundarySegments(new SpatialElementBoundaryOptions
                {
                    SpatialElementBoundaryLocation = SpatialElementBoundaryLocation.Finish,
                    StoreFreeBoundaryFaces = false
                }), "Finish")
                .Add(spatialElement.GetBoundarySegments(new SpatialElementBoundaryOptions
                {
                    SpatialElementBoundaryLocation = SpatialElementBoundaryLocation.CoreCenter,
                    StoreFreeBoundaryFaces = false
                }), "Core center")
                .Consume();
        }
    }
}

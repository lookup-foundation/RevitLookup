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

using RevitLookup.Descriptors.Elements;
using RevitLookup.Descriptors.Previews;

namespace RevitLookup.Descriptors.Spaces;

internal sealed class SpatialElementDescriptor(SpatialElement spatialElement) : ElementDescriptor(spatialElement)
{
    /// <inheritdoc />
    public override PreviewSource? GetPreviewSource()
    {
        // Revit returns a zero area for an element that is not placed or not enclosed
        return spatialElement.Area > 0 ? new BoundarySource(spatialElement) : null;
    }

    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(SpatialElement.Dispose)).Disable();
        configuration.Member(nameof(SpatialElement.GetBoundarySegments)).Resolve(ResolveGetBoundarySegments);
        return;

        IVariant ResolveGetBoundarySegments()
        {
            var locations = Enum.GetValues<SpatialElementBoundaryLocation>();
            var options = new[] { true, false }.SelectMany(_ => locations, static (storeFreeBoundaryFaces, location) => new SpatialElementBoundaryOptions
            {
                SpatialElementBoundaryLocation = location,
                StoreFreeBoundaryFaces = storeFreeBoundaryFaces
            });

            return Variants.ForEach(options.ToArray(), GetOptionsName, spatialElement.GetBoundarySegments);
        }

        static string GetOptionsName(SpatialElementBoundaryOptions options)
        {
            return options.StoreFreeBoundaryFaces ? $"{options.SpatialElementBoundaryLocation}, store free boundary faces" : options.SpatialElementBoundaryLocation.ToString();
        }
    }
}

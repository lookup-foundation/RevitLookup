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

namespace RevitLookup.Descriptors.Views;

internal sealed class ElevationMarkerDescriptor(ElevationMarker elevationMarker) : ElementDescriptor(elevationMarker)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(ElevationMarker.Dispose)).Disable();
        configuration.Member(nameof(ElevationMarker.IsAvailableIndex)).Resolve(() => Variants.ForRange(elevationMarker.MaximumViewCount, elevationMarker.IsAvailableIndex));
        configuration.Member(nameof(ElevationMarker.GetViewId)).Resolve(ResolveGetViewId);
        return;

        IVariant ResolveGetViewId()
        {
            var variants = Variants.Values<ElementId>(elevationMarker.MaximumViewCount);
            for (var index = 0; index < elevationMarker.MaximumViewCount; index++)
            {
                // An available index is an index without a view
                if (elevationMarker.IsAvailableIndex(index))
                {
                    continue;
                }

                var viewId = elevationMarker.GetViewId(index);
                var view = elevationMarker.Document.GetElement(viewId);
                variants.Add(viewId, $"Index {index}: {GetName(view)}, ID{viewId}");
            }

            return variants;
        }
    }
}

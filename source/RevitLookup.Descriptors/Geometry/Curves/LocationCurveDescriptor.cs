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

namespace RevitLookup.Descriptors.Geometry.Curves;

internal sealed class LocationCurveDescriptor(LocationCurve locationCurve) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(LocationCurve.Dispose)).Disable();
        configuration.Member("ElementsAtJoin").Resolve(() => ForPoints(locationCurve.get_ElementsAtJoin));
        configuration.Member("JoinType").Resolve(() => ForPoints(locationCurve.get_JoinType));
    }

    private static IVariant ForPoints<TResult>(Func<int, TResult> resolve)
    {
        return Variants.Values<TResult>(2)
            .Add(resolve(0), "Point 0")
            .Add(resolve(1), "Point 1");
    }
}

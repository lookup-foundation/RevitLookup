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

namespace RevitLookup.Descriptors.Views;

internal sealed class PlanViewRangeDescriptor(PlanViewRange viewRange) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(PlanViewRange.Dispose)).Disable();
        configuration.Member(nameof(PlanViewRange.GetOffset)).Resolve(() => ForPlanes(viewRange.GetOffset));
        configuration.Member(nameof(PlanViewRange.GetLevelId)).Resolve(() => ForPlanes(viewRange.GetLevelId));
    }

    private static IVariant ForPlanes<TResult>(Func<PlanViewPlane, TResult> resolve)
    {
        (PlanViewPlane Plane, string Name)[] planes =
        [
            (PlanViewPlane.TopClipPlane, "Top clip plane"),
            (PlanViewPlane.CutPlane, "Cut plane"),
            (PlanViewPlane.BottomClipPlane, "Bottom clip plane"),
            (PlanViewPlane.UnderlayBottom, "Underlay bottom")
        ];

        return Variants.ForEach(planes, static item => item.Name, item => resolve(item.Plane));
    }
}

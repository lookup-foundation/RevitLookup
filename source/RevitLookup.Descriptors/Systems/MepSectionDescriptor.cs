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

namespace RevitLookup.Descriptors.Systems;

internal sealed class MepSectionDescriptor(MEPSection mepSection) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(MEPSection.Dispose)).Disable();
        configuration.Member(nameof(MEPSection.GetElementIds)).Resolve(() => ForElements(static elementId => elementId));
        configuration.Member(nameof(MEPSection.GetCoefficient)).Resolve(() => ForElements(mepSection.GetCoefficient));
        configuration.Member(nameof(MEPSection.GetPressureDrop)).Resolve(() => ForElements(mepSection.GetPressureDrop));
        configuration.Member(nameof(MEPSection.GetSegmentLength)).Resolve(() => ForElements(mepSection.GetSegmentLength));
        configuration.Member(nameof(MEPSection.IsMain)).Resolve(() => ForElements(mepSection.IsMain));
    }

    private IVariant ForElements<TResult>(Func<ElementId, TResult> resolve)
    {
        return Variants.ForEach(mepSection.GetElementIds().ToArray(), static elementId => $"ID{elementId}", resolve);
    }
}

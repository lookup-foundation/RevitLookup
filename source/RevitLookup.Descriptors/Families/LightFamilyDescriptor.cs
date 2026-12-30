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

using Autodesk.Revit.DB.Lighting;

namespace RevitLookup.Descriptors.Families;

internal sealed class LightFamilyDescriptor(LightFamily lightFamily) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(LightFamily.Dispose)).Disable();
        configuration.Member(nameof(LightFamily.GetLightTypeName)).Resolve(() => ForLightTypes(lightFamily.GetLightTypeName));
        configuration.Member(nameof(LightFamily.GetLightType)).Resolve(() => ForLightTypes(lightFamily.GetLightType));
    }

    private IVariant ForLightTypes<TResult>(Func<int, TResult> resolve)
    {
        return Variants.ForEach(Enumerable.Range(0, lightFamily.GetNumberOfLightTypes()).ToArray(), lightFamily.GetLightTypeName, resolve);
    }
}

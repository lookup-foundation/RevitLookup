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

using Autodesk.Revit.DB.Visual;

namespace RevitLookup.Descriptors.Appearance;

internal sealed class AssetPropertiesDescriptor(AssetProperties assetProperties) : Descriptor, IDescriptorConfigurator
{
    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(AssetProperties.Dispose)).Disable();
        configuration.Member(nameof(AssetProperties.Get)).Resolve(() => ForProperties(static property => property));
        configuration.Member(nameof(AssetProperties.FindByName)).Resolve(() => ForProperties(property => assetProperties.FindByName(property.Name)));
    }

    private IVariant ForProperties(Func<AssetProperty, AssetProperty> resolve)
    {
        var properties = Enumerable.Range(0, assetProperties.Size).Select(assetProperties.Get).ToArray();
        return Variants.ForEach(properties, static property => property.Name, resolve);
    }
}

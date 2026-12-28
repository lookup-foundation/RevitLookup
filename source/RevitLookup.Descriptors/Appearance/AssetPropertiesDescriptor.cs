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
        configuration.Member(nameof(AssetProperties.Get)).Resolve(() => Variants.ForRange(assetProperties.Size, assetProperties.Get));
        configuration.Member(nameof(AssetProperties.FindByName)).Resolve(ResolveFindByName);
        return;

        IVariant ResolveFindByName()
        {
            var names = Enumerable.Range(0, assetProperties.Size).Select(index => assetProperties.Get(index).Name).ToArray();
            return Variants.ForEach(names, static name => name, assetProperties.FindByName);
        }
    }
}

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

namespace RevitLookup.Descriptors.Hosts;

/// <summary>
///     Describes the layers of a wall or a floor.
/// </summary>
/// <param name="compoundStructure">The layers.</param>
internal sealed class CompoundStructureDescriptor(CompoundStructure compoundStructure) : Descriptor, IDescriptorConfigurator, IDescriptorPreviewer
{
    /// <inheritdoc />
    public PreviewSource GetPreviewSource()
    {
        return new CompoundStructureSource(compoundStructure);
    }

    /// <inheritdoc />
    public void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(CompoundStructure.Dispose)).Disable();
        configuration.Member(nameof(CompoundStructure.GetLayerWidth)).Resolve(() => Variants.ForRange("Layer", compoundStructure.LayerCount, compoundStructure.GetLayerWidth));
        configuration.Member(nameof(CompoundStructure.IsCoreLayer)).Resolve(() => Variants.ForRange("Layer", compoundStructure.LayerCount, compoundStructure.IsCoreLayer));
    }
}

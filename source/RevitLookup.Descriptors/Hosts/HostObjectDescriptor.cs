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

namespace RevitLookup.Descriptors.Hosts;

internal class HostObjectDescriptor(HostObject hostObject) : ElementDescriptor(hostObject)
{
    /// <inheritdoc />
    public override PreviewSource? GetPreviewSource()
    {
        var hostType = hostObject.Document.GetElement(hostObject.GetTypeId()) as HostObjAttributes;
        return hostType?.GetCompoundStructure() is { } structure ? new CompoundStructureSource(structure) : base.GetPreviewSource();
    }

    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(HostObject.Dispose)).Disable();
        configuration.Member(nameof(HostObject.FindInserts)).Resolve(() => hostObject.FindInserts(addRectOpenings: true, includeShadows: true, includeEmbeddedWalls: true, includeSharedEmbeddedInserts: true));

        configuration.Extension(nameof(HostObjectUtils.GetBottomFaces)).Register(() => HostObjectUtils.GetBottomFaces(hostObject));
        configuration.Extension(nameof(HostObjectUtils.GetTopFaces)).Register(() => HostObjectUtils.GetTopFaces(hostObject));
        configuration.Extension(nameof(HostObjectUtils.GetSideFaces)).Register(ResolveGetSideFaces);
        return;

        IVariant ResolveGetSideFaces()
        {
            return Variants.Values<IList<Reference>>(2)
                .Add(HostObjectUtils.GetSideFaces(hostObject, ShellLayerType.Interior), "Interior")
                .Add(HostObjectUtils.GetSideFaces(hostObject, ShellLayerType.Exterior), "Exterior");
        }
    }
}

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

namespace RevitLookup.Descriptors.Elements;

internal sealed class PartDescriptor(Part part) : ElementDescriptor(part)
{
    /// <inheritdoc />
    public override void Configure(IMemberConfigurator configuration)
    {
        configuration.Member(nameof(Part.Dispose)).Disable();

        configuration.Extension(nameof(PartUtils.IsMergedPart)).Register(() => PartUtils.IsMergedPart(part));
        configuration.Extension(nameof(PartUtils.IsPartDerivedFromLink)).Register(() => PartUtils.IsPartDerivedFromLink(part));
        configuration.Extension(nameof(PartUtils.GetChainLengthToOriginal)).Register(() => PartUtils.GetChainLengthToOriginal(part));
        configuration.Extension(nameof(PartUtils.GetMergedParts)).Register(() => PartUtils.GetMergedParts(part));
        configuration.Extension(nameof(PartUtils.ArePartsValidForDivide)).Register(() => PartUtils.ArePartsValidForDivide(part.Document, [part.Id]));
        configuration.Extension(nameof(PartUtils.FindMergeableClusters)).Register(() => PartUtils.FindMergeableClusters(part.Document, [part.Id]));
        configuration.Extension(nameof(PartUtils.ArePartsValidForMerge)).Register(() => PartUtils.ArePartsValidForMerge(part.Document, [part.Id]));
        configuration.Extension(nameof(PartUtils.GetAssociatedPartMaker)).Register(() => PartUtils.GetAssociatedPartMaker(part.Document, part.Id));
        configuration.Extension(nameof(PartUtils.GetSplittingCurves)).Register(() => PartUtils.GetSplittingCurves(part.Document, part.Id));
        configuration.Extension(nameof(PartUtils.GetSplittingElements)).Register(() => PartUtils.GetSplittingElements(part.Document, part.Id));
    }
}

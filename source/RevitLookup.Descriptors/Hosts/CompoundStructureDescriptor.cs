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

        configuration.Member(nameof(CompoundStructure.CanLayerBeStructuralMaterial)).Resolve(() => ForLayers(compoundStructure.CanLayerBeStructuralMaterial));
        configuration.Member(nameof(CompoundStructure.CanLayerBeVariable)).Resolve(() => ForLayers(compoundStructure.CanLayerBeVariable));
        configuration.Member(nameof(CompoundStructure.CanLayerWidthBeNonZero)).Resolve(() => ForLayers(compoundStructure.CanLayerWidthBeNonZero));
        configuration.Member(nameof(CompoundStructure.GetDeckEmbeddingType)).Resolve(() => ForLayers(compoundStructure.GetDeckEmbeddingType));
        configuration.Member(nameof(CompoundStructure.GetDeckProfileId)).Resolve(() => ForLayers(compoundStructure.GetDeckProfileId));
        configuration.Member(nameof(CompoundStructure.GetLayerFunction)).Resolve(() => ForLayers(compoundStructure.GetLayerFunction));
        configuration.Member(nameof(CompoundStructure.GetLayerWidth)).Resolve(() => ForLayers(compoundStructure.GetLayerWidth));
        configuration.Member(nameof(CompoundStructure.GetMaterialId)).Resolve(() => ForLayers(compoundStructure.GetMaterialId));
        configuration.Member(nameof(CompoundStructure.GetPreviousNonZeroLayerIndex)).Resolve(() => ForLayers(compoundStructure.GetPreviousNonZeroLayerIndex));
        configuration.Member(nameof(CompoundStructure.GetRegionsAssociatedToLayer)).Resolve(() => ForLayers(compoundStructure.GetRegionsAssociatedToLayer));
        configuration.Member(nameof(CompoundStructure.IsCoreLayer)).Resolve(() => ForLayers(compoundStructure.IsCoreLayer));
        configuration.Member(nameof(CompoundStructure.IsStructuralDeck)).Resolve(() => ForLayers(compoundStructure.IsStructuralDeck));
        configuration.Member(nameof(CompoundStructure.ParticipatesInWrapping)).Resolve(() => ForLayers(compoundStructure.ParticipatesInWrapping));

        configuration.Member(nameof(CompoundStructure.GetLayerAssociatedToRegion)).Resolve(() => ForRegions(compoundStructure.GetLayerAssociatedToRegion));
        configuration.Member(nameof(CompoundStructure.GetRegionEnvelope)).Resolve(() => ForRegions(compoundStructure.GetRegionEnvelope));
        configuration.Member(nameof(CompoundStructure.GetWidth)).When(static parameters => parameters.Length == 1).Resolve(() => ForRegions(compoundStructure.GetWidth));
        configuration.Member(nameof(CompoundStructure.IsRectangularRegion)).Resolve(() => ForRegions(compoundStructure.IsRectangularRegion));
        configuration.Member(nameof(CompoundStructure.IsSimpleRegion)).Resolve(() => ForRegions(compoundStructure.IsSimpleRegion));

        configuration.Member(nameof(CompoundStructure.GetAdjacentRegions)).Resolve(() => ForSegments(compoundStructure.GetAdjacentRegions));
        configuration.Member(nameof(CompoundStructure.GetSegmentCoordinate)).Resolve(() => ForSegments(compoundStructure.GetSegmentCoordinate));
        configuration.Member(nameof(CompoundStructure.GetSegmentOrientation)).Resolve(() => ForSegments(compoundStructure.GetSegmentOrientation));

        configuration.Member(nameof(CompoundStructure.GetCoreBoundaryLayerIndex)).Resolve(() => Variants.ForEnum<ShellLayerType, int>(compoundStructure.GetCoreBoundaryLayerIndex));
        configuration.Member(nameof(CompoundStructure.GetNumberOfShellLayers)).Resolve(() => Variants.ForEnum<ShellLayerType, int>(compoundStructure.GetNumberOfShellLayers));
        configuration.Member(nameof(CompoundStructure.GetOffsetForLocationLine)).Resolve(() => Variants.ForEnum<WallLocationLine, double>(compoundStructure.GetOffsetForLocationLine));
        configuration.Member(nameof(CompoundStructure.GetWallSweepsInfo)).Resolve(() => Variants.ForEnum<WallSweepType, IList<WallSweepInfo>>(compoundStructure.GetWallSweepsInfo));
    }

    private IVariant ForLayers<TResult>(Func<int, TResult> resolve)
    {
        return Variants.ForRange("Layer", compoundStructure.LayerCount, resolve);
    }

    private IVariant ForRegions<TResult>(Func<int, TResult> resolve)
    {
        return Variants.ForEach(compoundStructure.GetRegionIds().ToArray(), static regionId => $"Region {regionId}", resolve);
    }

    private IVariant ForSegments<TResult>(Func<int, TResult> resolve)
    {
        return Variants.ForEach(compoundStructure.GetSegmentIds().ToArray(), static segmentId => $"Segment {segmentId}", resolve);
    }
}
